using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Prehospitalaria.Web.Data;
using Prehospitalaria.Web.DTOs;

namespace Prehospitalaria.Tests;

/// <summary>Aplicación de pruebas con SQLite temporal y configuración explícita (sin secretos reales).</summary>
public sealed class FabricaApp : WebApplicationFactory<Program>
{
    public const string Token = "token-de-prueba-0123456789";
    public const string Admin = "admin.prueba";
    public const string ClaveAdmin = "Clave-de-prueba-123";
    private readonly string _archivoBd = Path.Combine(Path.GetTempPath(), $"prehosp-test-{Guid.NewGuid():N}.db");

    public string ArchivoBd => _archivoBd;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Provider"] = "Sqlite",
            ["ConnectionStrings:Default"] = $"Data Source={_archivoBd}",
            ["Ingest:ApiToken"] = Token,
            ["RateLimit:IngestPerMinute"] = "10000",
            ["Seed:AdminUser"] = Admin,
            ["Seed:AdminPassword"] = ClaveAdmin,
        }));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { if (File.Exists(_archivoBd)) File.Delete(_archivoBd); } catch (IOException) { /* limpieza best effort */ }
    }
}

public sealed class ApiIntegracionTests(FabricaApp fabrica) : IClassFixture<FabricaApp>
{
    private readonly HttpClient _cli = fabrica.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static string Contrato() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Samples", "atencion-contrato.json"));

    private static string ContratoCon(string clientRecordId, Action<JsonObject>? cambios = null)
    {
        var nodo = JsonNode.Parse(Contrato())!.AsObject();
        nodo["clientRecordId"] = clientRecordId;
        cambios?.Invoke(nodo);
        return nodo.ToJsonString();
    }

    private static HttpRequestMessage Post(string cuerpo, bool conToken = true)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/atenciones")
        {
            Content = new StringContent(cuerpo, Encoding.UTF8, "application/json"),
        };
        if (conToken) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", FabricaApp.Token);
        return req;
    }

    private static JsonDocument Leer(string texto) => JsonDocument.Parse(texto);

    [Fact]
    public async Task Health_publico_responde_ok_sin_secretos()
    {
        var r = await _cli.GetAsync("/api/v1/health");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var texto = await r.Content.ReadAsStringAsync();
        Assert.Contains("\"status\":\"ok\"", texto);
        Assert.DoesNotContain(FabricaApp.Token, texto);
    }

    [Fact]
    public async Task Recepcion_sin_token_responde_401()
    {
        var r = await _cli.SendAsync(Post(Contrato(), conToken: false));
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Recepcion_valida_responde_201_y_confirma_el_mismo_clientRecordId()
    {
        const string id = "prueba-valida-0001";
        var r = await _cli.SendAsync(Post(ContratoCon(id)));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);

        using var doc = Leer(await r.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.GetProperty("received").GetBoolean());
        Assert.Equal(id, doc.RootElement.GetProperty("clientRecordId").GetString());
        Assert.False(doc.RootElement.GetProperty("duplicate").GetBoolean());
        Assert.True(doc.RootElement.TryGetProperty("receivedAt", out _));
        Assert.True(doc.RootElement.TryGetProperty("id", out _));
    }

    [Fact]
    public async Task Reenviar_el_mismo_clientRecordId_no_duplica()
    {
        const string id = "prueba-idempotente-0002";
        var primera = await _cli.SendAsync(Post(ContratoCon(id)));
        var segunda = await _cli.SendAsync(Post(ContratoCon(id)));
        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
        Assert.Equal(HttpStatusCode.OK, segunda.StatusCode);

        using var d1 = Leer(await primera.Content.ReadAsStringAsync());
        using var d2 = Leer(await segunda.Content.ReadAsStringAsync());
        Assert.Equal(d1.RootElement.GetProperty("id").GetString(), d2.RootElement.GetProperty("id").GetString());
        Assert.True(d2.RootElement.GetProperty("duplicate").GetBoolean());

        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.Atenciones.CountAsync(a => a.ClientRecordId == id));
    }

    [Fact]
    public async Task El_payload_conserva_campos_desconocidos()
    {
        const string id = "prueba-campos-0003";
        var r = await _cli.SendAsync(Post(ContratoCon(id, o => ((JsonObject)o["datos"]!)["campoNuevoDeVersionFutura"] = "valor-de-prueba")));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);

        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var a = await db.Atenciones.AsNoTracking().SingleAsync(x => x.ClientRecordId == id);
        Assert.Equal("valor-de-prueba", a.Payload.RootElement.GetProperty("campoNuevoDeVersionFutura").GetString());
        Assert.Equal("PACIENTE FICTICIO UNO", a.PacienteNombre);
        Assert.Equal("Amarillo", a.Urgencia);   // los chips llegan como arreglos y se indexan como texto
        Assert.Equal("0001", a.Folio);
    }

    [Fact]
    public async Task Schema_no_soportado_responde_422_con_detalle()
    {
        var r = await _cli.SendAsync(Post(ContratoCon("prueba-schema-0004", o => o["schemaVersion"] = 99)));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode);
        var texto = await r.Content.ReadAsStringAsync();
        Assert.Contains("schemaVersion", texto);
    }

    [Fact]
    public async Task Sin_datos_responde_422()
    {
        var r = await _cli.SendAsync(Post(ContratoCon("prueba-sin-datos-0005", o => o.Remove("datos"))));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode);
    }

    [Fact]
    public async Task Json_malformado_responde_400()
    {
        var r = await _cli.SendAsync(Post("{ esto no es json"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Consultas_sin_sesion_responden_401_y_no_redirigen()
    {
        var lista = await _cli.GetAsync("/api/v1/atenciones");
        var exportar = await _cli.GetAsync("/api/v1/atenciones/export?formato=csv");
        Assert.Equal(HttpStatusCode.Unauthorized, lista.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, exportar.StatusCode);
    }

    [Fact]
    public async Task Admin_inicia_sesion_consulta_detalle_y_exporta()
    {
        const string id = "prueba-consulta-0006";
        Assert.Equal(HttpStatusCode.Created, (await _cli.SendAsync(Post(ContratoCon(id)))).StatusCode);

        // Formulario de acceso con token antifalsificación de Razor Pages.
        var paginaLogin = await (await _cli.GetAsync("/Account/Login")).Content.ReadAsStringAsync();
        var token = Regex.Match(paginaLogin, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        if (token.Length == 0)
            token = Regex.Match(paginaLogin, "value=\"([^\"]+)\"[^>]*name=\"__RequestVerificationToken\"").Groups[1].Value;
        Assert.NotEmpty(token);

        var login = await _cli.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Usuario"] = FabricaApp.Admin,
            ["Input.Password"] = FabricaApp.ClaveAdmin,
        }));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var lista = await _cli.GetAsync($"/api/v1/atenciones?q={Uri.EscapeDataString("PACIENTE FICTICIO")}");
        Assert.Equal(HttpStatusCode.OK, lista.StatusCode);
        using (var doc = Leer(await lista.Content.ReadAsStringAsync()))
            Assert.True(doc.RootElement.GetProperty("total").GetInt32() >= 1);

        using (var scope = fabrica.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var guid = (await db.Atenciones.AsNoTracking().SingleAsync(a => a.ClientRecordId == id)).Id;

            var detalle = await _cli.GetAsync($"/api/v1/atenciones/{guid}");
            Assert.Equal(HttpStatusCode.OK, detalle.StatusCode);
            Assert.Contains("PACIENTE FICTICIO UNO", await detalle.Content.ReadAsStringAsync());
        }

        var csv = await _cli.GetAsync("/api/v1/atenciones/export?formato=csv");
        Assert.Equal(HttpStatusCode.OK, csv.StatusCode);
        Assert.Contains("clientRecordId", await csv.Content.ReadAsStringAsync());

        using var scope2 = fabrica.Services.CreateScope();
        var db2 = scope2.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await db2.AuditEvents.AnyAsync(e => e.Accion == "Exportar"));
    }

    [Fact]
    public void Validador_rechaza_identificadores_y_fechas_invalidas()
    {
        using var doc = Leer("{\"clientRecordId\":\"x\",\"schemaVersion\":1,\"usuario\":\"u\",\"fecha\":\"06/12/2026\",\"datos\":{}}");
        var (entrada, errores) = AtencionValidator.Validar(doc.RootElement);
        Assert.Null(entrada);
        Assert.Contains("clientRecordId", errores.Keys);
        Assert.Contains("fecha", errores.Keys);
    }
}
