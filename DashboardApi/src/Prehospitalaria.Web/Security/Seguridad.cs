using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Prehospitalaria.Web.Models;

namespace Prehospitalaria.Web.Security;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Capturista = "Capturista";
    public const string Consulta = "Consulta";
    public static readonly string[] Todos = [Admin, Capturista, Consulta];

    /// <summary>Lectura del dashboard y API de consulta. Capturista no tiene acceso al dashboard.</summary>
    public const string LecturaPolicy = "Lectura";
    public const string AdminPolicy = "Administrador";
}

/// <summary>
/// Autenticación del endpoint de recepción. Los dispositivos envían "Authorization: Bearer &lt;token&gt;".
/// Falla cerrado: sin token configurado, nada se acepta. AllowAnonymous solo existe para desarrollo
/// y Program.cs impide activarlo en Production.
/// </summary>
public static class IngestAuth
{
    public static bool Autorizado(HttpRequest request, IConfiguration config)
    {
        if (config.GetValue<bool>("Ingest:AllowAnonymous")) return true;

        var esperado = config["Ingest:ApiToken"];
        if (string.IsNullOrWhiteSpace(esperado)) return false;

        const string prefijo = "Bearer ";
        var encabezado = request.Headers.Authorization.ToString();
        if (!encabezado.StartsWith(prefijo, StringComparison.Ordinal)) return false;

        var dado = Encoding.UTF8.GetBytes(encabezado[prefijo.Length..].Trim());
        var real = Encoding.UTF8.GetBytes(esperado);
        return dado.Length == real.Length && CryptographicOperations.FixedTimeEquals(dado, real);
    }
}

public static class DbSeeder
{
    /// <summary>Crea roles y, si no existe ningún administrador, el inicial desde variables de entorno.</summary>
    public static async Task SeedAsync(IServiceProvider sp, IConfiguration config, CancellationToken ct = default)
    {
        var roles = sp.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var rol in RoleNames.Todos)
            if (!await roles.RoleExistsAsync(rol)) await roles.CreateAsync(new IdentityRole<Guid>(rol));

        var usuario = config["Seed:AdminUser"];
        var clave = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(clave)) return;

        var users = sp.GetRequiredService<UserManager<AppUser>>();
        if ((await users.GetUsersInRoleAsync(RoleNames.Admin)).Count > 0) return;

        var admin = new AppUser { UserName = usuario.Trim().ToLowerInvariant(), Nombre = "Administrador", Activo = true };
        var res = await users.CreateAsync(admin, clave);
        if (!res.Succeeded)
            throw new InvalidOperationException("No se pudo crear el administrador inicial. Revisa Seed__AdminPassword (mínimo 12 caracteres).");
        await users.AddToRoleAsync(admin, RoleNames.Admin);
    }
}
