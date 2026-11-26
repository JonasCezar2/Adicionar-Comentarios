using System.Net.Mail;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace FishImpress;

public static class FeatureRoutes
{
    public static void MapFeatureRoutes(this WebApplication app)
    {
        app.MapGet("/api/projetos/{id:int}", async (int id, FishDb db) =>
        {
            var project = await db.Projects.Include(x => x.Creator).Include(x => x.Images).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsArchived);
            if (project is null) return Results.NotFound();
            var images = new[] { Demo.ProjectCover(project) }.Concat(project.Images.OrderBy(x => x.Position).Select(x => x.Url))
                .Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
            var hasModel = await db.ProjectModels.AnyAsync(model => model.ProjectId == id);
            return Results.Json(new { project.Id, project.Title, project.Description, project.Category, project.Style,
                project.Process, project.Material, project.PriceCents, HasModel = hasModel, Images = images,
                Creator = new { project.Creator.Name, project.Creator.Handle, IsDemo = Demo.IsDemo(project.Creator) } });
        });

        app.MapPost("/contato/{id:int}", async (int id, HttpContext ctx, FishDb db, IAntiforgery af) =>
        {
            if (!await af.IsRequestValidAsync(ctx)) return Results.BadRequest();
            var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsArchived);
            if (project is null) return Results.NotFound();
            var form = await ctx.Request.ReadFormAsync();
            if (form["website"].ToString().Length > 0) return Results.Redirect("/projeto/" + id);
            var name = form["nome"].ToString().Trim();
            var email = form["email"].ToString().Trim();
            var message = form["mensagem"].ToString().Trim();
            if (name.Length is < 2 or > 80 || email.Length is < 5 or > 200 || !MailAddress.TryCreate(email, out _) || message.Length is < 20 or > 2000)
                return Results.BadRequest("Confira nome, e-mail e mensagem (20 a 2000 caracteres).");
            db.ContactMessages.Add(new ContactMessage { CreatorId = project.CreatorId, ProjectId = project.Id,
                SenderName = name, SenderEmail = email, Body = message });
            await db.SaveChangesAsync();
            return Results.Redirect("/projeto/" + id + "?contato=enviado");
        }).RequireRateLimiting("contact");

        app.MapGet("/mensagens", async (HttpContext ctx, FishDb db, IAntiforgery af) =>
        {
            var id = CurrentId(ctx);
            if (id is null) return Results.Redirect("/entrar");
            var messages = await db.ContactMessages.Include(x => x.Project).Where(x => x.CreatorId == id)
                .OrderByDescending(x => x.CreatedAt).Take(100).AsNoTracking().ToListAsync();
            return Html(Pages.Inbox(ctx, af, messages));
        });

        app.MapGet("/planos", async (HttpContext ctx, FishDb db, IAntiforgery af) =>
        {
            var creator = CurrentId(ctx) is int id ? await db.Creators.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id) : null;
            return Html(Pages.Plans(ctx, af, creator));
        });

        app.MapPost("/assinatura/iniciar", () => Results.StatusCode(StatusCodes.Status410Gone));

        app.MapGet("/assinatura/retorno", async (HttpContext ctx, FishDb db, MercadoPagoBilling billing) =>
        {
            var id = CurrentId(ctx);
            if (id is null) return Results.Redirect("/entrar");
            var creator = await db.Creators.FindAsync(id.Value);
            if (creator?.MercadoPagoSubscriptionId is null) return Results.Redirect("/planos");
            var subscription = await billing.GetAsync(creator.MercadoPagoSubscriptionId, ctx.RequestAborted);
            if (subscription is not null && MercadoPagoBilling.Apply(creator, subscription)) await db.SaveChangesAsync();
            return Results.Redirect("/planos");
        });

        app.MapPost("/assinatura/atualizar", async (HttpContext ctx, FishDb db, IAntiforgery af, MercadoPagoBilling billing) =>
        {
            var id = CurrentId(ctx);
            if (id is null) return Results.Redirect("/entrar");
            if (!await af.IsRequestValidAsync(ctx)) return Results.BadRequest();
            var creator = await db.Creators.FindAsync(id.Value);
            if (creator?.MercadoPagoSubscriptionId is null) return Results.Redirect("/planos");
            var subscription = await billing.GetAsync(creator.MercadoPagoSubscriptionId, ctx.RequestAborted);
            if (subscription is not null && MercadoPagoBilling.Apply(creator, subscription)) await db.SaveChangesAsync();
            return Results.Redirect("/planos");
        });

        app.MapPost("/webhooks/mercadopago", async (HttpContext ctx, FishDb db, MercadoPagoBilling billing) =>
        {
            if (ctx.Request.ContentLength is > 16384) return Results.StatusCode(413);
            using var document = await JsonDocument.ParseAsync(ctx.Request.Body, cancellationToken: ctx.RequestAborted);
            var root = document.RootElement;
            var type = root.TryGetProperty("type", out var t) ? t.GetString() : ctx.Request.Query["type"].ToString();
            if (type != "subscription_preapproval") return Results.Ok();
            var eventId = root.TryGetProperty("data", out var data) && data.TryGetProperty("id", out var item) ? item.ToString() : ctx.Request.Query["data.id"].ToString();
            if (!MercadoPagoBilling.ValidWebhook(ctx.Request, eventId)) return Results.Unauthorized();
            var creator = await db.Creators.FirstOrDefaultAsync(x => x.MercadoPagoSubscriptionId == eventId);
            if (creator is null) return Results.Ok();
            var subscription = await billing.GetAsync(eventId, ctx.RequestAborted);
            if (subscription is null) return Results.StatusCode(503);
            if (MercadoPagoBilling.Apply(creator, subscription)) await db.SaveChangesAsync();
            return Results.Ok();
        });
    }

    private static int? CurrentId(HttpContext ctx) => int.TryParse(ctx.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    private static IResult Html(string html) => Results.Content(html, "text/html; charset=utf-8");
}
