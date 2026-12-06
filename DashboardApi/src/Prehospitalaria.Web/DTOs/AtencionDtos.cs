using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Prehospitalaria.Web.DTOs;

/// <summary>Entrada validada de POST /api/v1/atenciones. "Datos" se conserva tal cual llega.</summary>
public sealed record AtencionEntrada(
    string ClientRecordId,
    int SchemaVersion,
    string Usuario,
    string? RegistradoPor,
    DateOnly? Fecha,
    DateTimeOffset? CreatedAt,
    JsonElement Datos);

public sealed record FiltroAtenciones(
    string? Q,
    DateOnly? Desde,
    DateOnly? Hasta,
    string? Urgencia,
    string? Usuario,
    int Pagina = 1,
    int TamanoPagina = 20);

public sealed record AtencionResumen(
    Guid Id,
    string ClientRecordId,
    string? Folio,
    string? Paciente,
    string Usuario,
    DateOnly? FechaAtencion,
    string? Urgencia,
    string? Triage,
    DateTime ReceivedAt);

public static class AtencionValidator
{
    /// <summary>Tamaño máximo del cuerpo. Kestrel aplica además un límite global de 1 MB.</summary>
    public const int MaxBodyBytes = 512 * 1024;
    public const int MaxCampos = 400;
    public static readonly int[] VersionesSoportadas = [1];

    // Acepta UUID y también identificadores de respaldo generados por navegadores sin crypto.randomUUID.
    private static readonly Regex IdValido = new(@"^[A-Za-z0-9][A-Za-z0-9\-_.]{7,63}$", RegexOptions.Compiled);

    public static (AtencionEntrada? Entrada, Dictionary<string, string[]> Errores) Validar(JsonElement raiz)
    {
        var errores = new Dictionary<string, List<string>>();
        void Error(string campo, string mensaje)
        {
            if (!errores.TryGetValue(campo, out var lista)) errores[campo] = lista = new List<string>();
            lista.Add(mensaje);
        }

        if (raiz.ValueKind != JsonValueKind.Object)
            return (null, new Dictionary<string, string[]> { ["body"] = ["Se espera un objeto JSON."] });

        string? Texto(string nombre, bool requerido, int max)
        {
            if (!raiz.TryGetProperty(nombre, out var v) || v.ValueKind == JsonValueKind.Null)
            {
                if (requerido) Error(nombre, "Es obligatorio.");
                return null;
            }
            if (v.ValueKind != JsonValueKind.String) { Error(nombre, "Debe ser texto."); return null; }
            var s = v.GetString()!.Trim();
            if (requerido && s.Length == 0) { Error(nombre, "No puede estar vacío."); return null; }
            if (s.Length > max) { Error(nombre, $"Máximo {max} caracteres."); return null; }
            return s;
        }

        var id = Texto("clientRecordId", true, 64);
        if (id is not null && !IdValido.IsMatch(id)) Error("clientRecordId", "Formato de identificador no válido.");

        var version = 0;
        if (!raiz.TryGetProperty("schemaVersion", out var sv) || sv.ValueKind != JsonValueKind.Number
            || !sv.TryGetInt32(out version) || !VersionesSoportadas.Contains(version))
            Error("schemaVersion", $"Versión no soportada. Válidas: {string.Join(", ", VersionesSoportadas)}.");

        var usuario = Texto("usuario", true, 100);
        var registrado = Texto("registradoPor", false, 200);

        DateOnly? fecha = null;
        var fechaTexto = Texto("fecha", false, 10);
        if (fechaTexto is not null)
        {
            if (DateOnly.TryParseExact(fechaTexto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f)) fecha = f;
            else Error("fecha", "Usa el formato YYYY-MM-DD.");
        }

        DateTimeOffset? creado = null;
        var creadoTexto = Texto("createdAt", false, 40);
        if (creadoTexto is not null)
        {
            if (DateTimeOffset.TryParse(creadoTexto, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var c)) creado = c.ToUniversalTime();
            else Error("createdAt", "Usa fecha ISO-8601.");
        }

        if (!raiz.TryGetProperty("datos", out var datos) || datos.ValueKind != JsonValueKind.Object)
            Error("datos", "Es obligatorio y debe ser un objeto.");
        else if (datos.EnumerateObject().Count() > MaxCampos)
            Error("datos", "Demasiados campos.");

        if (errores.Count > 0)
            return (null, errores.ToDictionary(k => k.Key, k => k.Value.ToArray()));

        return (new AtencionEntrada(id!, version, usuario!, registrado, fecha, creado, datos), new Dictionary<string, string[]>());
    }
}
