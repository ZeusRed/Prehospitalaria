using System.Text.Json;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Prehospitalaria.Web.Data;
using Prehospitalaria.Web.DTOs;
using Prehospitalaria.Web.Models;
using Prehospitalaria.Web.Security;
using Prehospitalaria.Web.Services;

namespace Prehospitalaria.Web.Endpoints;

public static class ApiEndpoints
{
    public static string Version => typeof(ApiEndpoints).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public static void MapApiPrehospitalaria(this WebApplication app)
    {
        // Salud técnica: no revela secretos ni datos clínicos.
        app.MapGet("/health", async (AppDbContext db) =>
        {
            bool dbOk;
            try { dbOk = await db.Database.CanConnectAsync(); }
            catch (Exception) { dbOk = false; }
            return Results.Json(new { status = dbOk ? "ok" : "degraded", db = dbOk ? "ok" : "unavailable", service = "Prehospitalaria.Web", version = Version },
                statusCode: dbOk ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
        }).AllowAnonymous();

        var api = app.MapGroup("/api/v1");

        // Prueba de conexión para la app móvil (sin datos clínicos y sin tocar la base de datos).
        api.MapGet("/health", () => Results.Json(new { status = "ok", service = "Prehospitalaria.Web", version = Version }))
            .AllowAnonymous();

        // Recepción de una atención desde el dispositivo (idempotente).
        api.MapPost("/atenciones", async (HttpContext ctx, AtencionService svc, IConfiguration config, ILogger<AtencionService> log) =>
        {
            if (!IngestAuth.Autorizado(ctx.Request, config)) return Results.Unauthorized();
            if (ctx.Request.ContentLength is > AtencionValidator.MaxBodyBytes)
                return Results.Json(new { error = "payload_demasiado_grande" }, statusCode: StatusCodes.Status413PayloadTooLarge);

            JsonDocument cuerpo;
            try { cuerpo = await JsonDocument.ParseAsync(ctx.Request.Body, cancellationToken: ctx.RequestAborted); }
            catch (JsonException) { return Results.Json(new { error = "json_invalido" }, statusCode: StatusCodes.Status400BadRequest); }

            using (cuerpo)
            {
                var (entrada, errores) = AtencionValidator.Validar(cuerpo.RootElement);
                if (entrada is null)
                    return Results.Json(new { error = "validacion", errors = errores }, statusCode: StatusCodes.Status422UnprocessableEntity);

                var (respuesta, status) = await svc.RecibirAsync(entrada, ctx.RequestAborted);
                log.LogInformation("Atención recibida con estado HTTP {Status}.", status);   // sin contenido clínico
                return Results.Json(respuesta, statusCode: status);
            }
        }).RequireRateLimiting("ingest").AllowAnonymous();

        // Consultas protegidas por rol (cookie de sesión del dashboard).
        api.MapGet("/atenciones", async (HttpRequest req, AtencionService svc, CancellationToken ct) =>
        {
            var f = FiltroDesde(req);
            var (items, total) = await svc.ListarAsync(f, ct);
            return Results.Ok(new { items, total, pagina = f.Pagina, tamanoPagina = f.TamanoPagina });
        }).RequireAuthorization(RoleNames.LecturaPolicy);

        api.MapGet("/atenciones/export", async (HttpRequest req, AtencionService svc, AppDbContext db, ClaimsPrincipal usuario, CancellationToken ct) =>
        {
            var formato = (req.Query["formato"].FirstOrDefault() ?? "json").ToLowerInvariant();
            var f = FiltroDesde(req) with { Pagina = 1, TamanoPagina = 5000 };
            var sello = DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture);
            var actor = usuario.Identity?.Name ?? "desconocido";

            if (formato == "csv")
            {
                var filas = await svc.ExportarResumenAsync(f, ct);
                db.AuditEvents.Add(new AuditEvent { At = DateTime.UtcNow, Actor = actor, Accion = "Exportar", Detalle = $"csv; {filas.Count} registro(s)" });
                await db.SaveChangesAsync(ct);
                return Results.File(ExportadorCsv.Generar(filas), "text/csv; charset=utf-8", $"atenciones-{sello}.csv");
            }

            var completos = await svc.ExportarCompletoAsync(f, ct);
            db.AuditEvents.Add(new AuditEvent { At = DateTime.UtcNow, Actor = actor, Accion = "Exportar", Detalle = $"json; {completos.Count} registro(s)" });
            await db.SaveChangesAsync(ct);
            var json = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(completos.Select(a => new
            {
                a.Id, a.ClientRecordId, a.SchemaVersion, a.Usuario, a.RegistradoPor, a.FechaAtencion,
                a.CreatedAtLocal, a.ReceivedAt, datos = a.Payload.RootElement,
            }));
            return Results.File(json, "application/json", $"atenciones-{sello}.json");
        }).RequireAuthorization(RoleNames.LecturaPolicy);

        api.MapGet("/atenciones/{id:guid}", async (Guid id, AtencionService svc, CancellationToken ct) =>
        {
            var a = await svc.ObtenerAsync(id, ct);
            return a is null ? Results.NotFound() : Results.Ok(new
            {
                a.Id, a.ClientRecordId, a.SchemaVersion, a.Usuario, a.RegistradoPor, a.FechaAtencion,
                a.CreatedAtLocal, a.ReceivedAt, datos = a.Payload.RootElement,
            });
        }).RequireAuthorization(RoleNames.LecturaPolicy);

        api.MapGet("/dashboard/resumen", async (DashboardService dash, CancellationToken ct) =>
            Results.Ok(await dash.ResumenAsync(ct))).RequireAuthorization(RoleNames.LecturaPolicy);
    }

    private static FiltroAtenciones FiltroDesde(HttpRequest r)
    {
        string? S(string k) => r.Query[k].FirstOrDefault();
        DateOnly? D(string k) => DateOnly.TryParseExact(S(k), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        var pagina = int.TryParse(S("pagina"), out var p) ? Math.Max(1, p) : 1;
        var tamano = int.TryParse(S("tamano"), out var t) ? Math.Clamp(t, 1, 100) : 20;
        return new FiltroAtenciones(
            AtencionService.Recortar(S("q"), 100), D("desde"), D("hasta"),
            AtencionService.Recortar(S("urgencia"), 40), AtencionService.Recortar(S("usuario"), 100),
            pagina, tamano);
    }
}
