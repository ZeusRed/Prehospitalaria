using Microsoft.EntityFrameworkCore;
using Prehospitalaria.Web.Data;
using Prehospitalaria.Web.Security;

namespace Prehospitalaria.Web.Services;

/// <summary>
/// Prepara la base al arrancar. Va como IHostedService para que "dotnet ef" no ejecute nada de esto.
/// En PostgreSQL las migraciones NO se aplican solas salvo Database__MigrateOnStartup=true (despliegue controlado).
/// </summary>
public sealed class InicializadorBaseDatos(IServiceProvider sp, IConfiguration config, ILogger<InicializadorBaseDatos> log)
    : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var proveedor = config["Database:Provider"] ?? "Postgres";

        if (proveedor.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            await db.Database.EnsureCreatedAsync(ct);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(config.GetConnectionString("Default")))
                throw new InvalidOperationException("Falta ConnectionStrings__Default (cadena de conexión PostgreSQL).");

            if (config.GetValue<bool>("Database:MigrateOnStartup"))
            {
                log.LogInformation("Aplicando migraciones de base de datos.");
                await db.Database.MigrateAsync(ct);
            }
        }

        await DbSeeder.SeedAsync(scope.ServiceProvider, config, ct);
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
