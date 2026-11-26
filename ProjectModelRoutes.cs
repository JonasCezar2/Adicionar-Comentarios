using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

namespace FishImpress;

internal static class ProjectModelRoutes
{
    public static void MapProjectModels(this WebApplication app)
    {
        app.MapGet("/projeto/{id:int}/modelo-3d", async (int id, HttpContext ctx, FishDb db) =>
        {
            var data = await db.ProjectModels.AsNoTracking()
                .Where(model => model.ProjectId == id && !model.Project.IsArchived)
                .Select(model => model.Data).SingleOrDefaultAsync(ctx.RequestAborted);
            if (data is null) return Results.NotFound();
            ctx.Response.Headers.CacheControl = "no-store";
            ctx.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.File(data, ProjectModelUpload.ContentType);
        });

        app.MapPost("/projeto/{id:int}/modelo-3d", async (int id, HttpContext ctx, FishDb db, IAntiforgery antiforgery) =>
        {
            if (!int.TryParse(ctx.User.FindFirstValue(ClaimTypes.NameIdentifier), out var creatorId))
                return Results.Unauthorized();

            var ct = ctx.RequestAborted;
            var owner = await db.Projects.AsNoTracking().Where(p => p.Id == id && !p.IsArchived)
                .Select(p => (int?)p.CreatorId).SingleOrDefaultAsync(ct);
            if (owner is null) return Results.NotFound();
            if (owner != creatorId) return Results.StatusCode(StatusCodes.Status403Forbidden);

            if (ctx.Request.ContentLength > ProjectModelUpload.MaxRequestBytes) return Back(id, "invalido");
            if (ctx.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
                limit.MaxRequestBodySize = ProjectModelUpload.MaxRequestBytes;
            if (!ctx.Request.HasFormContentType) return Results.BadRequest();
            ctx.Features.Set<IFormFeature>(new FormFeature(ctx.Request, new FormOptions
            {
                MultipartBodyLengthLimit = ProjectModelUpload.MaxBytes,
                ValueCountLimit = 4
            }));

            IFormCollection form;
            try
            {
                form = await ctx.Request.ReadFormAsync(ct);
                if (!await antiforgery.IsRequestValidAsync(ctx)) return Results.BadRequest();
            }
            catch (InvalidDataException)
            {
                return Back(id, "invalido");
            }
            catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
            {
                return Back(id, "invalido");
            }

            if (form["acao"] == "remover")
            {
                await db.ProjectModels.Where(m => m.ProjectId == id).ExecuteDeleteAsync(ct);
                return Back(id, "removido");
            }

            var upload = form.Files.GetFile("modelo");
            var data = upload is null ? null : await ProjectModelUpload.ReadAsync(upload, ct);
            if (data is null) return Back(id, "invalido");

            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "ProjectModels" ("ProjectId", "Data")
                VALUES ({id}, {data})
                ON CONFLICT ("ProjectId") DO UPDATE SET "Data" = excluded."Data"
                """, ct);
            return Back(id, "salvo");
        }).RequireRateLimiting("project-model");
    }

    private static IResult Back(int id, string status) => Results.Redirect($"/projeto/{id}?modelo={status}#modelo-3d");
}
