using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Prehospitalaria.Web.Models;
using Prehospitalaria.Web.Services;

namespace Prehospitalaria.Web.Pages.Atenciones;

public sealed class DetalleModel(AtencionService svc) : PageModel
{
    public Atencion? Registro { get; private set; }
    public List<KeyValuePair<string, string>> Campos { get; } = [];

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken ct)
    {
        Registro = await svc.ObtenerAsync(id, ct);
        if (Registro is null) return NotFound();

        foreach (var propiedad in Registro.Payload.RootElement.EnumerateObject())
            Campos.Add(new KeyValuePair<string, string>(propiedad.Name, Mostrar(propiedad.Value)));
        return Page();
    }

    private static string Mostrar(JsonElement v) => v.ValueKind switch
    {
        JsonValueKind.String => v.GetString() ?? string.Empty,
        JsonValueKind.Array => string.Join(", ", v.EnumerateArray().Select(Mostrar)),
        JsonValueKind.Null => string.Empty,
        _ => v.GetRawText(),
    };
}
