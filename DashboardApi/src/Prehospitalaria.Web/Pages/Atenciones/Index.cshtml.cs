using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Prehospitalaria.Web.DTOs;
using Prehospitalaria.Web.Services;

namespace Prehospitalaria.Web.Pages.Atenciones;

public sealed class IndexModel(AtencionService svc) : PageModel
{
    public const int Tamano = 20;

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? Desde { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? Hasta { get; set; }
    [BindProperty(SupportsGet = true)] public string? Urgencia { get; set; }
    [BindProperty(SupportsGet = true)] public string? Usuario { get; set; }
    [BindProperty(SupportsGet = true)] public int Pagina { get; set; } = 1;

    public IReadOnlyList<AtencionResumen> Items { get; private set; } = [];
    public int Total { get; private set; }
    public int TotalPaginas => Math.Max(1, (int)Math.Ceiling(Total / (double)Tamano));

    /// <summary>Cadena de consulta con los filtros actuales (para paginación y exportación).</summary>
    public string Query(int? pagina = null, string? formato = null)
    {
        var partes = new List<string>();
        void Agregar(string clave, string? valor)
        {
            if (!string.IsNullOrWhiteSpace(valor)) partes.Add($"{clave}={Uri.EscapeDataString(valor)}");
        }
        Agregar("q", Q);
        Agregar("desde", Desde?.ToString("yyyy-MM-dd"));
        Agregar("hasta", Hasta?.ToString("yyyy-MM-dd"));
        Agregar("urgencia", Urgencia);
        Agregar("usuario", Usuario);
        Agregar("formato", formato);
        if (pagina is { } p) partes.Add($"pagina={p}");
        return partes.Count == 0 ? string.Empty : "?" + string.Join("&", partes);
    }

    public async Task OnGetAsync(CancellationToken ct)
    {
        Pagina = Math.Max(1, Pagina);
        var filtro = new FiltroAtenciones(Q?.Trim(), Desde, Hasta, Urgencia?.Trim(), Usuario?.Trim(), Pagina, Tamano);
        (Items, Total) = await svc.ListarAsync(filtro, ct);
    }
}
