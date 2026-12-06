using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Prehospitalaria.Web.Data;
using Prehospitalaria.Web.Models;
using Prehospitalaria.Web.Security;

namespace Prehospitalaria.Web.Pages;

/// <summary>Administración de cuentas del dashboard. Solo Admin (ver Program.cs).</summary>
public sealed class UsuariosModel(UserManager<AppUser> users, AppDbContext db) : PageModel
{
    public sealed record Fila(Guid Id, string Usuario, string Nombre, string Rol, bool Activo);

    public List<Fila> Filas { get; private set; } = [];
    public string? Mensaje { get; private set; }

    [BindProperty] public NuevoUsuario Nuevo { get; set; } = new();

    public sealed class NuevoUsuario
    {
        [Required, StringLength(100)] public string Usuario { get; set; } = string.Empty;
        [Required, StringLength(200)] public string Nombre { get; set; } = string.Empty;
        [Required, DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
        [Required] public string Rol { get; set; } = RoleNames.Consulta;
    }

    public async Task OnGetAsync() => await CargarAsync();

    public async Task<IActionResult> OnPostCrearAsync()
    {
        if (!ModelState.IsValid || !RoleNames.Todos.Contains(Nuevo.Rol))
        {
            await CargarAsync();
            return Page();
        }

        var nuevo = new AppUser
        {
            UserName = Nuevo.Usuario.Trim().ToLowerInvariant(),
            Nombre = Nuevo.Nombre.Trim(),
            Activo = true,
        };
        var res = await users.CreateAsync(nuevo, Nuevo.Password);
        if (!res.Succeeded)
        {
            foreach (var e in res.Errors) ModelState.AddModelError(string.Empty, e.Description);
            await CargarAsync();
            return Page();
        }

        await users.AddToRoleAsync(nuevo, Nuevo.Rol);
        await Auditar("CrearUsuario", $"Rol {Nuevo.Rol}");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostActivarAsync(Guid id)
    {
        var u = await users.FindByIdAsync(id.ToString());
        if (u is not null)
        {
            u.Activo = !u.Activo;
            await users.UpdateAsync(u);
            await Auditar(u.Activo ? "ActivarUsuario" : "DesactivarUsuario", u.UserName ?? string.Empty);
        }
        return RedirectToPage();
    }

    private async Task CargarAsync()
    {
        var lista = await users.Users.OrderBy(u => u.UserName).ToListAsync();
        Filas = [];
        foreach (var u in lista)
        {
            var roles = await users.GetRolesAsync(u);
            Filas.Add(new Fila(u.Id, u.UserName ?? string.Empty, u.Nombre, roles.FirstOrDefault() ?? string.Empty, u.Activo));
        }
    }

    private async Task Auditar(string accion, string detalle)
    {
        db.AuditEvents.Add(new AuditEvent { At = DateTime.UtcNow, Actor = User.Identity?.Name ?? "desconocido", Accion = accion, Detalle = detalle });
        await db.SaveChangesAsync();
    }
}
