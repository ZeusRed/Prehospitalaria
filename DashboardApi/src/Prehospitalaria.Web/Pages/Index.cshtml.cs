using Microsoft.AspNetCore.Mvc.RazorPages;
using Prehospitalaria.Web.Services;

namespace Prehospitalaria.Web.Pages;

public sealed class IndexModel(DashboardService dashboard) : PageModel
{
    public ResumenDashboard Resumen { get; private set; } = new(0, 0, 0, 0, [], []);

    public async Task OnGetAsync(CancellationToken ct) => Resumen = await dashboard.ResumenAsync(ct);
}
