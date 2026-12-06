using System.Text.Json;
using Microsoft.AspNetCore.Identity;

namespace Prehospitalaria.Web.Models;

/// <summary>
/// Atención recibida desde la app móvil. Columnas indexables + payload completo (JSONB).
/// No contiene datos de autenticación de dispositivo.
/// </summary>
public class Atencion
{
    public Guid Id { get; set; }
    /// <summary>UUID generado en el teléfono. Clave idempotente única.</summary>
    public string ClientRecordId { get; set; } = string.Empty;
    public int SchemaVersion { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string? RegistradoPor { get; set; }
    /// <summary>Fecha de la atención (campo "fecha" del formulario).</summary>
    public DateOnly? FechaAtencion { get; set; }
    /// <summary>Marca de creación en el dispositivo (UTC).</summary>
    public DateTime? CreatedAtLocal { get; set; }
    /// <summary>Marca de recepción en el servidor (UTC).</summary>
    public DateTime ReceivedAt { get; set; }
    public string? Folio { get; set; }
    public string? PacienteNombre { get; set; }
    public string? Urgencia { get; set; }
    public string? Triage { get; set; }
    /// <summary>Objeto "datos" completo del formulario, sin pérdida de campos.</summary>
    public JsonDocument Payload { get; set; } = JsonDocument.Parse("{}");
}

/// <summary>Usuario del dashboard (Admin / Consulta). Los capturistas usan el dispositivo.</summary>
public class AppUser : IdentityUser<Guid>
{
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
}

/// <summary>Acciones administrativas y exportaciones. Nunca contiene datos clínicos.</summary>
public class AuditEvent
{
    public long Id { get; set; }
    public DateTime At { get; set; }
    public string Actor { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string? Detalle { get; set; }
}
