using System.Text.Json;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Prehospitalaria.Web.Data;
using Prehospitalaria.Web.Endpoints;
using Prehospitalaria.Web.Models;
using Prehospitalaria.Web.Security;
using Prehospitalaria.Web.Services;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var env = builder.Environment;

// Render y otros hosts inyectan PORT. Sin PORT se usa ASPNETCORE_URLS / el valor por defecto.
var puerto = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(puerto)) builder.WebHost.UseUrls($"http://0.0.0.0:{puerto}");

// Límite global de cuerpo (1 MB); el endpoint de recepción aplica uno menor.
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 1024 * 1024);

// ---------- Base de datos ----------
var proveedor = config["Database:Provider"] ?? "Postgres";
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (proveedor.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        o.UseSqlite(config.GetConnectionString("Default") ?? "Data Source=prehospitalaria-dev.db");
    else
        o.UseNpgsql(config.GetConnectionString("Default"));
});
builder.Services.AddHostedService<InicializadorBaseDatos>();

// ---------- Identidad y sesión del dashboard ----------
builder.Services.AddIdentity<AppUser, IdentityRole<Guid>>(o =>
{
    o.Password.RequiredLength = 12;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    o.User.RequireUniqueEmail = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "prehosp.sesion";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = env.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/Login";
    // Las rutas /api devuelven 401/403 en lugar de redirigir a la pantalla de acceso.
    o.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(RoleNames.LecturaPolicy, p => p.RequireRole(RoleNames.Admin, RoleNames.Consulta))
    .AddPolicy(RoleNames.AdminPolicy, p => p.RequireRole(RoleNames.Admin));

builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/", RoleNames.LecturaPolicy);
    o.Conventions.AllowAnonymousToPage("/Account/Login");
    o.Conventions.AuthorizePage("/Usuarios", RoleNames.AdminPolicy);
});

builder.Services.AddScoped<AtencionService>();
builder.Services.AddScoped<DashboardService>();

// ---------- CORS: solo los orígenes de la app móvil (sin credenciales) ----------
var origenes = (config["Cors:AllowedOrigins"] ?? string.Empty)
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(o => o.AddPolicy("AppMovil", p => p
    .WithOrigins(origenes)
    .WithMethods("GET", "POST", "OPTIONS")
    .WithHeaders("Content-Type", "Authorization", "Idempotency-Key", "Accept")));

// ---------- Límites de tasa (fijos por IP) ----------
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("ingest", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = config.GetValue("RateLimit:IngestPerMinute", 120),
            Window = TimeSpan.FromMinutes(1), QueueLimit = 0,
        }));
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = config.GetValue("RateLimit:LoginPerMinute", 10),
            Window = TimeSpan.FromMinutes(1), QueueLimit = 0,
        }));
});

// Detrás de un proxy (Render) se confía en X-Forwarded-For / Proto del proxy de la plataforma.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

// Con Production sin token, el endpoint de recepción responde 401 (falla cerrado).
if (app.Environment.IsProduction())
{
    if (config.GetValue<bool>("Ingest:AllowAnonymous"))
        throw new InvalidOperationException("Ingest:AllowAnonymous no puede estar activo en Production.");
    if (string.IsNullOrWhiteSpace(config["Ingest:ApiToken"]))
        app.Logger.LogWarning("Ingest:ApiToken no configurado: el endpoint de recepción rechazará todas las solicitudes.");
}

app.UseForwardedHeaders();
app.UseExceptionHandler(errores => errores.Run(async ctx =>
{
    // Sin detalles internos hacia el cliente.
    ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
    ctx.Response.ContentType = "application/json";
    await ctx.Response.WriteAsync(JsonSerializer.Serialize(new { error = "error_interno" }));
}));

app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    h["Referrer-Policy"] = "no-referrer";
    h["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'; script-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/health"))
        h["Cache-Control"] = "no-store";
    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
app.UseCors("AppMovil");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapApiPrehospitalaria();

app.Run();

// Necesario para WebApplicationFactory en las pruebas de integración.
public partial class Program { }
