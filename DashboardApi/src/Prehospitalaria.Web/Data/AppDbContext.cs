using System.Text.Json;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Prehospitalaria.Web.Models;

namespace Prehospitalaria.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, Microsoft.AspNetCore.Identity.IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Atencion> Atenciones => Set<Atencion>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Atencion>(e =>
        {
            e.ToTable("atenciones");
            e.HasKey(x => x.Id);
            e.Property(x => x.ClientRecordId).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.ClientRecordId).IsUnique();   // idempotencia en base de datos
            e.Property(x => x.Usuario).HasMaxLength(100).IsRequired();
            e.Property(x => x.RegistradoPor).HasMaxLength(200);
            e.Property(x => x.Folio).HasMaxLength(64);
            e.Property(x => x.PacienteNombre).HasMaxLength(200);
            e.Property(x => x.Urgencia).HasMaxLength(40);
            e.Property(x => x.Triage).HasMaxLength(40);
            e.Property(x => x.ReceivedAt).HasColumnType("timestamp with time zone");
            e.Property(x => x.CreatedAtLocal).HasColumnType("timestamp with time zone");
            e.HasIndex(x => x.FechaAtencion);
            e.HasIndex(x => x.ReceivedAt);
            e.HasIndex(x => x.Usuario);
            e.HasIndex(x => x.Urgencia);

            if (Database.IsSqlite())
            {
                // SQLite (solo desarrollo y pruebas): JSON como texto.
                e.Property(x => x.Payload).HasConversion(
                    d => d.RootElement.GetRawText(),
                    s => JsonDocument.Parse(s, default));
            }
            else
            {
                e.Property(x => x.Payload).HasColumnType("jsonb");   // PostgreSQL / Supabase
            }
        });

        b.Entity<AuditEvent>(e =>
        {
            e.ToTable("audit_events");
            e.HasKey(x => x.Id);
            e.Property(x => x.Actor).HasMaxLength(200).IsRequired();
            e.Property(x => x.Accion).HasMaxLength(60).IsRequired();
            e.Property(x => x.Detalle).HasMaxLength(500);
            e.Property(x => x.At).HasColumnType("timestamp with time zone");
            e.HasIndex(x => x.At);
        });
    }
}
