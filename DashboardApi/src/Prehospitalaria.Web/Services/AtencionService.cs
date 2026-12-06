using System.Linq.Expressions;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Prehospitalaria.Web.Data;
using Prehospitalaria.Web.DTOs;
using Prehospitalaria.Web.Models;

namespace Prehospitalaria.Web.Services;

public sealed record ConteoTexto(string Etiqueta, int Total);
public sealed record DiaConteo(DateOnly Dia, int Total);
public sealed record ResumenDashboard(
    int Total, int Hoy, int Ultimos7, int Ultimos30,
    IReadOnlyList<DiaConteo> PorDia, IReadOnlyList<ConteoTexto> PorUrgencia);

public sealed class AtencionService(AppDbContext db)
{
    private static readonly Expression<Func<Atencion, AtencionResumen>> Proyeccion =
        a => new AtencionResumen(a.Id, a.ClientRecordId, a.Folio, a.PacienteNombre, a.Usuario,
                                 a.FechaAtencion, a.Urgencia, a.Triage, a.ReceivedAt);

    /// <summary>
    /// Recibe una atención de forma idempotente. Si el clientRecordId ya existe devuelve el registro
    /// existente (200) sin crear duplicados. La unicidad la garantiza también el índice de base de datos.
    /// </summary>
    public async Task<(object Respuesta, int Status)> RecibirAsync(AtencionEntrada e, CancellationToken ct)
    {
        var existente = await BuscarPorClienteAsync(e.ClientRecordId, ct);
        if (existente is not null) return (Recibido(existente, duplicado: true), StatusCodes.Status200OK);

        var entidad = new Atencion
        {
            Id = Guid.NewGuid(),
            ClientRecordId = e.ClientRecordId,
            SchemaVersion = e.SchemaVersion,
            Usuario = e.Usuario,
            RegistradoPor = Recortar(e.RegistradoPor, 200),
            FechaAtencion = e.Fecha,
            CreatedAtLocal = e.CreatedAt?.UtcDateTime,
            ReceivedAt = DateTime.UtcNow,
            // Columnas indexables derivadas; el payload completo se conserva sin cambios.
            Folio = Recortar(Campo(e.Datos, "num"), 64),
            PacienteNombre = Recortar(Campo(e.Datos, "nombre"), 200),
            Urgencia = Recortar(Campo(e.Datos, "urg"), 40),
            Triage = Recortar(Campo(e.Datos, "triage"), 40),
            Payload = JsonDocument.Parse(e.Datos.GetRawText()),
        };

        db.Atenciones.Add(entidad);
        try
        {
            await db.SaveChangesAsync(ct);
            return (Recibido(entidad, duplicado: false), StatusCodes.Status201Created);
        }
        catch (DbUpdateException ex) when (EsClaveDuplicada(ex))
        {
            // Dos envíos simultáneos: el segundo encuentra el registro ya insertado por el primero.
            db.ChangeTracker.Clear();
            var ya = await BuscarPorClienteAsync(e.ClientRecordId, ct)
                ?? throw new InvalidOperationException("Conflicto de unicidad sin registro existente.", ex);
            return (Recibido(ya, duplicado: true), StatusCodes.Status200OK);
        }
    }

    public async Task<(IReadOnlyList<AtencionResumen> Items, int Total)> ListarAsync(FiltroAtenciones f, CancellationToken ct)
    {
        var q = Filtrar(f);
        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(a => a.FechaAtencion).ThenByDescending(a => a.ReceivedAt)
            .Skip((f.Pagina - 1) * f.TamanoPagina).Take(f.TamanoPagina)
            .Select(Proyeccion).ToListAsync(ct);
        return (items, total);
    }

    public Task<List<AtencionResumen>> ExportarResumenAsync(FiltroAtenciones f, CancellationToken ct) =>
        Filtrar(f).OrderByDescending(a => a.ReceivedAt).Take(5000).Select(Proyeccion).ToListAsync(ct);

    public Task<List<Atencion>> ExportarCompletoAsync(FiltroAtenciones f, CancellationToken ct) =>
        Filtrar(f).OrderByDescending(a => a.ReceivedAt).Take(5000).ToListAsync(ct);

    public Task<Atencion?> ObtenerAsync(Guid id, CancellationToken ct) =>
        db.Atenciones.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct);

    private IQueryable<Atencion> Filtrar(FiltroAtenciones f)
    {
        IQueryable<Atencion> q = db.Atenciones.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var texto = f.Q.Trim().ToLowerInvariant();
            var guid = Guid.TryParse(f.Q.Trim(), out var g) ? g : Guid.Empty;
            q = q.Where(a => a.Id == guid
                || a.ClientRecordId.ToLower() == texto
                || (a.Folio != null && a.Folio.ToLower().Contains(texto))
                || (a.PacienteNombre != null && a.PacienteNombre.ToLower().Contains(texto)));
        }
        if (f.Desde is { } desde) q = q.Where(a => a.FechaAtencion >= desde);
        if (f.Hasta is { } hasta) q = q.Where(a => a.FechaAtencion <= hasta);
        if (!string.IsNullOrWhiteSpace(f.Urgencia)) q = q.Where(a => a.Urgencia == f.Urgencia);
        if (!string.IsNullOrWhiteSpace(f.Usuario)) q = q.Where(a => a.Usuario == f.Usuario);
        return q;
    }

    private Task<Atencion?> BuscarPorClienteAsync(string clientRecordId, CancellationToken ct) =>
        db.Atenciones.AsNoTracking().FirstOrDefaultAsync(a => a.ClientRecordId == clientRecordId, ct);

    private static object Recibido(Atencion a, bool duplicado) => new
    {
        received = true,
        id = a.Id,
        clientRecordId = a.ClientRecordId,
        receivedAt = a.ReceivedAt,
        duplicate = duplicado,
    };

    /// <summary>Lee un campo del formulario. Los chips llegan como arrays; se unen en texto.</summary>
    public static string? Campo(JsonElement datos, string nombre)
    {
        if (!datos.TryGetProperty(nombre, out var v)) return null;
        return v.ValueKind switch
        {
            JsonValueKind.String => v.GetString(),
            JsonValueKind.Array => string.Join(", ", v.EnumerateArray()
                .Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString())),
            _ => null,
        };
    }

    public static string? Recortar(string? s, int max)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Trim();
        return s.Length > max ? s[..max] : s;
    }

    private static bool EsClaveDuplicada(DbUpdateException ex) => ex.InnerException switch
    {
        PostgresException pg => pg.SqlState == PostgresErrorCodes.UniqueViolation,
        SqliteException sq => sq.SqliteErrorCode == 19,
        _ => false,
    };
}

/// <summary>Exportación CSV con protección contra inyección de fórmulas en hojas de cálculo.</summary>
public static class ExportadorCsv
{
    public static byte[] Generar(IEnumerable<AtencionResumen> filas)
    {
        var sb = new StringBuilder();
        sb.AppendLine("id,clientRecordId,folio,paciente,usuario,fechaAtencion,urgencia,triage,recibido");
        foreach (var f in filas)
        {
            sb.AppendLine(string.Join(",",
                Celda(f.Id.ToString()), Celda(f.ClientRecordId), Celda(f.Folio), Celda(f.Paciente), Celda(f.Usuario),
                Celda(f.FechaAtencion?.ToString("yyyy-MM-dd")), Celda(f.Urgencia), Celda(f.Triage),
                Celda(f.ReceivedAt.ToString("yyyy-MM-ddTHH:mm:ssZ"))));
        }
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(sb.ToString())];
    }

    private static string Celda(string? valor)
    {
        var s = valor ?? string.Empty;
        if (s.Length > 0 && "=+-@\t\r".Contains(s[0])) s = "'" + s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }
}
