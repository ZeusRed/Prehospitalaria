using Microsoft.EntityFrameworkCore;
using Prehospitalaria.Web.Data;

namespace Prehospitalaria.Web.Services;

/// <summary>Métricas del dashboard. Solo cuenta atenciones recibidas por el servidor.</summary>
public sealed class DashboardService(AppDbContext db, IConfiguration config)
{
    public async Task<ResumenDashboard> ResumenAsync(CancellationToken ct)
    {
        var hoy = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, ZonaHorario()).Date);
        var inicio30 = hoy.AddDays(-29);

        var total = await db.Atenciones.CountAsync(ct);

        // Últimos 30 días: lista pequeña, se agrupa en memoria para evitar traducciones frágiles de DateOnly.
        var fechas = await db.Atenciones.AsNoTracking()
            .Where(a => a.FechaAtencion != null && a.FechaAtencion >= inicio30)
            .Select(a => a.FechaAtencion).ToListAsync(ct);

        int Desde(int dias) => fechas.Count(f => f >= hoy.AddDays(-(dias - 1)));

        var porDia = Enumerable.Range(0, 30)
            .Select(i => inicio30.AddDays(i))
            .Select(d => new DiaConteo(d, fechas.Count(f => f == d)))
            .ToList();

        // Se agrupa la columna tal cual y el texto "Sin dato" se resuelve en memoria: el proveedor no traduce "??" dentro de GroupBy.
        var grupos = await db.Atenciones.AsNoTracking()
            .GroupBy(a => a.Urgencia)
            .Select(g => new { Urgencia = g.Key, Total = g.Count() })
            .ToListAsync(ct);
        var porUrgencia = grupos
            .Select(g => new ConteoTexto(g.Urgencia ?? "Sin dato", g.Total))
            .OrderByDescending(x => x.Total)
            .ToList();

        return new ResumenDashboard(total, fechas.Count(f => f == hoy), Desde(7), Desde(30), porDia, porUrgencia);
    }

    private TimeZoneInfo ZonaHorario()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(config["Dashboard:TimeZone"] ?? "America/Mexico_City"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.Utc; }
        catch (InvalidTimeZoneException) { return TimeZoneInfo.Utc; }
    }
}
