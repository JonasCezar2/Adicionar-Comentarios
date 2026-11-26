using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using FishImpress;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Npgsql;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot")
});
if (int.TryParse(Environment.GetEnvironmentVariable("PORT"), out var railwayPort))
    builder.WebHost.UseUrls($"http://0.0.0.0:{railwayPort}");
var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? Environment.GetEnvironmentVariable("DATABASE_PRIVATE_URL");
if (builder.Environment.IsProduction() && string.IsNullOrWhiteSpace(databaseUrl))
    throw new InvalidOperationException("DATABASE_URL deve apontar para PostgreSQL em produção.");

builder.Services.AddDbContext<FishDb>(options =>
{
    if (string.IsNullOrWhiteSpace(databaseUrl))
    {
        var sqlitePath = Environment.GetEnvironmentVariable("SQLITE_PATH")
            ?? Path.Combine(builder.Environment.ContentRootPath, "fishimpress.db");
        options.UseSqlite(new SqliteConnectionStringBuilder { DataSource = sqlitePath }.ToString());
    }
    else
    {
        var uri = new Uri(databaseUrl);
        if (uri.Scheme is not ("postgres" or "postgresql"))
            throw new InvalidOperationException("DATABASE_URL deve usar postgres:// ou postgresql://.");
        var user = uri.UserInfo.Split(':', 2);
        var cs = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(user[0]),
            Password = user.Length > 1 ? Uri.UnescapeDataString(user[1]) : "",
            SslMode = uri.Host is "localhost" or "127.0.0.1" ? SslMode.Disable : SslMode.Prefer
        };
        options.UseNpgsql(cs.ConnectionString);
    }
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/entrar";
        options.Cookie.Name = "fishimpress.session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsProduction()
            ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
    });
var keyPath = Environment.GetEnvironmentVariable("DATA_PROTECTION_KEYS_PATH")
    ?? Path.Combine(builder.Environment.ContentRootPath, ".keys");
Directory.CreateDirectory(keyPath);
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keyPath));
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery();
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options => options.MultipartBodyLengthLimit = AvatarUpload.MaxBytes);
builder.Services.AddHttpClient<MercadoPagoBilling>(client => client.Timeout = TimeSpan.FromSeconds(12));
builder.Services.AddHttpClient<MarketplacePayments>(client =>
{
    client.BaseAddress = new Uri("https://api.mercadopago.com/");
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("marketplace", context =>
        RateLimitPartition.GetFixedWindowLimiter(CurrentId(context)?.ToString() ?? context.Connection.RemoteIpAddress?.ToString() ?? "visitor",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy("contact", context =>
    RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ =>
        new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
    options.AddPolicy("project-model", context =>
        RateLimitPartition.GetFixedWindowLimiter(CurrentId(context)?.ToString() ?? context.Connection.RemoteIpAddress?.ToString() ?? "visitor",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddScoped<IPasswordHasher<Creator>, PasswordHasher<Creator>>();

var app = builder.Build();
app.UseForwardedHeaders(new() { ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto });
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FishDb>();
    await DatabaseSetup.MigrateAsync(db);
    if (app.Configuration.GetValue<bool>("SEED_DEMO_PROFILES") ||
        Demo.HasConfiguredPasswords(app.Configuration) ||
        (app.Environment.IsDevelopment() && !await db.Creators.AnyAsync()))
        await Demo.Seed(db, app.Configuration);
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/", async (HttpContext ctx, FishDb db, IAntiforgery af, string? q, string? categoria, string? estilo, string? tecnica) =>
{
    if (!string.IsNullOrWhiteSpace(q))
        return Results.Redirect(QueryHelpers.AddQueryString("/pesquisa", new Dictionary<string, string?>
        {
            ["q"] = SearchTerm(q), ["categoria"] = categoria, ["estilo"] = estilo, ["tecnica"] = tecnica
        }));

    var items = await FilterProjects(db, categoria, estilo, tecnica).Include(x => x.Creator)
        .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Take(48).ToListAsync(ctx.RequestAborted);
    return Html(Pages.Home(ctx, af, items, categoria, estilo, tecnica));
});

app.MapGet("/pesquisa", async (HttpContext ctx, FishDb db, IAntiforgery af, string? q, string? categoria, string? estilo, string? tecnica, int? pagina) =>
{
    var query = SearchTerm(q);
    if (query.Length == 0)
        return Html(Pages.SearchResults(ctx, af, [], query, categoria, estilo, tecnica, 0, 1, 1));

    var literal = query.ToLowerInvariant().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
    var term = $"%{literal}%";
    var projects = FilterProjects(db, categoria, estilo, tecnica)
        .Where(x => EF.Functions.Like(x.Title.ToLower(), term, "\\") ||
            EF.Functions.Like(x.Description.ToLower(), term, "\\") ||
            EF.Functions.Like(x.Creator.Name.ToLower(), term, "\\") ||
            EF.Functions.Like(x.Creator.Handle, term, "\\"));
    const int pageSize = 24;
    var count = await projects.CountAsync(ctx.RequestAborted);
    var pages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize));
    var page = Math.Clamp(pagina ?? 1, 1, pages);
    var items = await projects.Include(x => x.Creator)
        .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
        .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ctx.RequestAborted);
    return Html(Pages.SearchResults(ctx, af, items, query, categoria, estilo, tecnica, count, page, pages));
});

static IQueryable<Project> FilterProjects(FishDb db, string? categoria, string? estilo, string? tecnica)
{
    var projects = db.Projects.Where(x => !x.IsArchived).AsNoTracking();
    if (!string.IsNullOrWhiteSpace(categoria)) projects = projects.Where(x => x.Category == categoria);
    if (!string.IsNullOrWhiteSpace(estilo)) projects = projects.Where(x => x.Style == estilo);
    if (!string.IsNullOrWhiteSpace(tecnica)) projects = projects.Where(x => x.Process == tecnica);
    return projects;
}

static string SearchTerm(string? q)
{
    var trimmed = q?.Trim() ?? "";
    if (trimmed.Length > 100)
    {
        var length = char.IsHighSurrogate(trimmed[99]) ? 99 : 100;
        return trimmed[..length];
    }
    return trimmed;
}

app.MapGet("/projeto/{id:int}", async (int id, HttpContext ctx, FishDb db, IAntiforgery af, MarketplacePayments payments) =>
{
    var project = await db.Projects.Include(x => x.Creator).Include(x => x.Images).AsNoTracking()
        .FirstOrDefaultAsync(x => x.Id == id && !x.IsArchived);
    if (project is null) return Results.NotFound();
    var checkoutReady = project.PriceCents > 0 && payments.Enabled &&
        await db.MarketplaceSellers.AnyAsync(s => s.CreatorId == project.CreatorId && s.LiveMode != payments.IsTest);
    var hasModel = await db.ProjectModels.AnyAsync(model => model.ProjectId == id, ctx.RequestAborted);
    return Html(Pages.ProjectPage(ctx, af, project, checkoutReady, hasModel));
});

app.MapGet("/criador/{handle}", async (string handle, HttpContext ctx, FishDb db, IAntiforgery af) =>
{
    var creator = await db.Creators.AsNoTracking().FirstOrDefaultAsync(x => x.Handle == handle);
    if (creator is null) return Results.NotFound();
    var items = await db.Projects.Where(x => x.CreatorId == creator.Id && !x.IsArchived).Include(x => x.Creator)
        .OrderByDescending(x => x.CreatedAt).AsNoTracking().ToListAsync();
    return Html(Pages.CreatorPage(ctx, af, creator, items));
});

app.MapGet("/entrar", (HttpContext ctx, IAntiforgery af) => Html(Pages.Auth(ctx, af, false)));
app.MapGet("/cadastrar", (HttpContext ctx, IAntiforgery af) => Html(Pages.Auth(ctx, af, true)));

app.MapPost("/cadastrar", async (HttpContext ctx, FishDb db, IPasswordHasher<Creator> hasher, IAntiforgery af) =>
{
    if (!await af.IsRequestValidAsync(ctx)) return Results.BadRequest();
    var f = await ctx.Request.ReadFormAsync();
    var name = f["nome"].ToString().Trim();
    var handle = f["usuario"].ToString().Trim().ToLowerInvariant();
    var email = f["email"].ToString().Trim().ToLowerInvariant();
    var password = f["senha"].ToString();
    string? error = null;
    if (!InputRules.ValidRegistration(name, handle, email, password))
        error = "Confira nome, usuário, e-mail e senha (mínimo de 8 caracteres).";
    else if (await db.Creators.AnyAsync(x => x.Email == email || x.Handle == handle))
        error = "E-mail ou nome de usuário já cadastrado.";
    if (error is not null) return Html(Pages.Auth(ctx, af, true, error));
    var creator = new Creator { Name = name, Handle = handle, Email = email };
    creator.PasswordHash = hasher.HashPassword(creator, password);
    db.Creators.Add(creator);
    await db.SaveChangesAsync();
    await SignIn(ctx, creator);
    return Results.Redirect("/perfil");
});

app.MapPost("/entrar", async (HttpContext ctx, FishDb db, IPasswordHasher<Creator> hasher, IAntiforgery af) =>
{
    if (!await af.IsRequestValidAsync(ctx)) return Results.BadRequest();
    var f = await ctx.Request.ReadFormAsync();
    var email = f["email"].ToString().Trim().ToLowerInvariant();
    var creator = await db.Creators.FirstOrDefaultAsync(x => x.Email == email);
    if (creator is null || hasher.VerifyHashedPassword(creator, creator.PasswordHash, f["senha"].ToString()) == PasswordVerificationResult.Failed)
        return Html(Pages.Auth(ctx, af, false, "E-mail ou senha inválidos."));
    await SignIn(ctx, creator);
    return Results.Redirect("/criador/" + creator.Handle);
});

app.MapPost("/sair", async (HttpContext ctx, IAntiforgery af) =>
{
    if (!await af.IsRequestValidAsync(ctx)) return Results.BadRequest();
    await ctx.SignOutAsync();
    return Results.Redirect("/");
});

app.MapGet("/perfil", async (HttpContext ctx, FishDb db, IAntiforgery af) =>
{
    var id = CurrentId(ctx);
    if (id is null) return Results.Redirect("/entrar");
    var creator = await db.Creators.FindAsync(id.Value);
    return creator is null ? Results.Redirect("/entrar") : Html(Pages.EditProfile(ctx, af, creator));
});

app.MapGet("/avatar/{id:int}", async (int id, HttpContext ctx, FishDb db) =>
{
    var avatar = await db.CreatorAvatars.AsNoTracking().Where(x => x.CreatorId == id)
        .Select(x => new { x.Data, x.Creator.AvatarMimeType }).FirstOrDefaultAsync();
    if (avatar is null || avatar.AvatarMimeType is null) return Results.NotFound();
    ctx.Response.Headers["Cache-Control"] = "no-store";
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    return Results.File(avatar.Data, avatar.AvatarMimeType);
});

app.MapPost("/perfil", async (HttpContext ctx, FishDb db, IAntiforgery af) =>
{
    var id = CurrentId(ctx);
    if (id is null) return Results.Redirect("/entrar");
    var creator = await db.Creators.FindAsync(id.Value);
    if (creator is null) return Results.Redirect("/entrar");
    const string sizeError = "A foto precisa ter até 2 MB. Escolha uma imagem menor e tente novamente.";
    IResult ProfileError(string message, int status)
        => Results.Content(Pages.EditProfile(ctx, af, creator, message), "text/html; charset=utf-8", statusCode: status);

    if (ctx.Request.ContentLength > AvatarUpload.MaxBytes + 64 * 1024)
        return ProfileError(sizeError, StatusCodes.Status413PayloadTooLarge);
    IFormCollection form;
    try
    {
        form = await ctx.Request.ReadFormAsync();
        if (!await af.IsRequestValidAsync(ctx))
            return ProfileError("Seu formulário expirou. Escolha a foto novamente e salve.", StatusCodes.Status400BadRequest);
    }
    catch (InvalidDataException)
    {
        return ProfileError(sizeError, StatusCodes.Status413PayloadTooLarge);
    }
    var name = form["nome"].ToString().Trim();
    if (name.Length is < 2 or > 80) return Html(Pages.EditProfile(ctx, af, creator, "Informe um nome de 2 a 80 caracteres."));
    var upload = form.Files.GetFile("avatar");
    AvatarImage? image = null;
    if (upload is not null && upload.FileName.Length > 0)
    {
        if (upload.Length > AvatarUpload.MaxBytes) return ProfileError(sizeError, StatusCodes.Status413PayloadTooLarge);
        image = await AvatarUpload.ReadAsync(upload, ctx.RequestAborted);
        if (image is null) return Html(Pages.EditProfile(ctx, af, creator, "Envie uma imagem PNG, JPG ou WebP válida de até 2 MB."));
    }
    creator.Name = name;
    creator.Bio = form["bio"].ToString().Trim()[..Math.Min(form["bio"].ToString().Trim().Length, 500)];
    creator.Style = form["estilo"].ToString().Trim()[..Math.Min(form["estilo"].ToString().Trim().Length, 60)];
    creator.Location = form["local"].ToString().Trim()[..Math.Min(form["local"].ToString().Trim().Length, 80)];
    if (image is not null)
    {
        var stored = await db.CreatorAvatars.FindAsync(id.Value);
        if (stored is null) db.CreatorAvatars.Add(new CreatorAvatar { CreatorId = id.Value, Data = image.Data });
        else stored.Data = image.Data;
        creator.AvatarMimeType = image.MimeType;
        creator.AvatarUrl = null;
    }
    else if (form["remover_avatar"] == "1")
    {
        var stored = await db.CreatorAvatars.FindAsync(id.Value);
        if (stored is not null) db.CreatorAvatars.Remove(stored);
        creator.AvatarMimeType = null;
        creator.AvatarUrl = null;
    }
    await db.SaveChangesAsync();
    return Results.Redirect("/perfil?salvo=1");
});

app.MapGet("/publicar", async (HttpContext ctx, FishDb db, IAntiforgery af) =>
{
    var id = CurrentId(ctx);
    if (id is null) return Results.Redirect("/entrar");
    if (!await db.Creators.AnyAsync(c => c.Id == id)) return Results.Redirect("/entrar");
    return Html(Pages.Publish(ctx, af));
});

app.MapPost("/publicar", async (HttpContext ctx, FishDb db, IAntiforgery af) =>
{
    var id = CurrentId(ctx);
    if (id is null) return Results.Unauthorized();
    if (!await af.IsRequestValidAsync(ctx)) return Results.BadRequest();
    if (!await db.Creators.AnyAsync(c => c.Id == id)) return Results.Unauthorized();
    var f = await ctx.Request.ReadFormAsync();
    if (!MarketplaceListing.TryPrice(f["preco"].ToString(), out var price))
        return Html(Pages.Publish(ctx, af, "Informe um preço em reais com até duas casas decimais."));
    var productionDays = 0;
    if (price > 0 && !MarketplaceListing.TryProductionDays(f["prazo"].ToString(), out productionDays))
        return Html(Pages.Publish(ctx, af, $"Para vender uma peça, informe o prazo de produção e postagem, de 1 a {MarketplaceListing.MaxProductionDays} dias corridos."));
    var title = f["titulo"].ToString().Trim();
    var description = f["descricao"].ToString().Trim();
    var category = f["categoria"].ToString();
    var style = f["estilo"].ToString();
    var process = f["tecnica"].ToString();
    var material = f["material"].ToString().Trim();
    var image = InputRules.SafeImageUrl(f["imagem"].ToString());
    var rawExtras = f["imagens_extras"].ToString().Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    var extras = rawExtras.Select(InputRules.SafeImageUrl).ToArray();
    if (!InputRules.ValidProject(title, description, category, style, process, material, image) ||
        rawExtras.Length >= 10 || extras.Any(x => x is null) || extras.Distinct().Count() != extras.Length)
        return Html(Pages.Publish(ctx, af, "Confira os campos e informe até 10 URLs HTTPS de imagens válidas."));
    var project = new Project { CreatorId = id.Value, Title = title, Description = description,
        Category = category, Style = style, Process = process, Material = material, ImageUrl = image, PriceCents = price, ProductionDays = productionDays };
    project.Images = extras.Select((url, index) => new ProjectImage { Url = url!, Position = index + 1 }).ToList();
    db.Projects.Add(project);
    await db.SaveChangesAsync();
    return Results.Redirect("/projeto/" + project.Id);
});

app.MapPost("/projeto/{id:int}/excluir", async (int id, HttpContext ctx, FishDb db, IAntiforgery af) =>
{
    var current = CurrentId(ctx);
    if (current is null) return Results.Unauthorized();
    if (!await af.IsRequestValidAsync(ctx)) return Results.BadRequest();
    var project = await db.Projects.FindAsync(id);
    if (project is null) return Results.NotFound();
    if (project.CreatorId != current) return Results.StatusCode(StatusCodes.Status403Forbidden);
    project.IsArchived = true;
    await db.SaveChangesAsync();
    var creator = await db.Creators.FindAsync(current.Value);
    return Results.Redirect("/criador/" + creator!.Handle);
});

app.MapFeatureRoutes();
app.MapProjectModels();
app.MapMarketplace();

app.Run();

static IResult Html(string html) => Results.Content(html, "text/html; charset=utf-8");
static int? CurrentId(HttpContext ctx) => int.TryParse(ctx.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
static Task SignIn(HttpContext ctx, Creator creator) => ctx.SignInAsync(
    CookieAuthenticationDefaults.AuthenticationScheme,
    new ClaimsPrincipal(new ClaimsIdentity([
        new Claim(ClaimTypes.NameIdentifier, creator.Id.ToString()),
        new Claim(ClaimTypes.Name, creator.Name)
    ], CookieAuthenticationDefaults.AuthenticationScheme)));
