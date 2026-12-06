# Sistema de atención prehospitalaria

Dos proyectos independientes:

- **[AppMovil/](AppMovil/)**: PWA para capturar atenciones en Android e iPhone, con funcionamiento offline, borradores, registros locales y sincronización con endpoint configurable.
- **[DashboardApi/](DashboardApi/)**: API REST y dashboard administrativo en ASP.NET Core 10 con PostgreSQL (EF Core).

Documentación: [ARQUITECTURA.md](ARQUITECTURA.md) · [CONTRATO_API.md](CONTRATO_API.md) · [DEPLOY_NETLIFY_RENDER_SUPABASE.md](DEPLOY_NETLIFY_RENDER_SUPABASE.md) · [AUDITORIA_FUENTE.md](AUDITORIA_FUENTE.md) · [CHANGELOG.md](CHANGELOG.md)

> Prototipo para pruebas con **datos ficticios**. No usar con datos reales de pacientes sin controles institucionales.

## Enlaces publicados

- **App móvil (PWA, funciona offline):** https://zeusred.github.io/Prehospitalaria/
- **Repositorio:** https://github.com/ZeusRed/Prehospitalaria (público, requisito de GitHub Pages en plan gratuito)
- **API y dashboard:** pendientes de desplegar en Render con base en Neon o Supabase (ver [opciones comparadas](DEPLOY_NETLIFY_RENDER_SUPABASE.md#opciones-gratuitas-comparadas-revisado-en-diciembre-de-2026)).

> Nota sobre la raíz del repositorio: `index.html`, `sw.js`, `manifest.webmanifest` e `icons/` son de la PWA anterior, conservados en el historial. **No forman parte de la app nueva**: GitHub Pages publica solo `AppMovil/`. Pueden eliminarse sin afectar la app.

## Ejecutar en local

### API y dashboard

Requisito: .NET SDK 10.

```bash
cd DashboardApi
dotnet test                       # 11 pruebas de integración (SQLite temporal)
cd src/Prehospitalaria.Web
ASPNETCORE_ENVIRONMENT=Development \
Seed__AdminUser=admin.local Seed__AdminPassword=Clave-de-prueba-123 \
dotnet run --urls http://127.0.0.1:5055
```

En Development usa SQLite (`prehospitalaria-dev.db`) y el token de desarrollo `dev-only-token-no-usar-en-produccion`, definido en `appsettings.Development.json`. En Production, el token y la base son obligatorios por variables de entorno.

Dashboard: `http://127.0.0.1:5055/` (usuario `admin.local`).

### App móvil

```bash
cd AppMovil
python3 -m http.server 8080
```

Abrir `http://localhost:8080`. Para que la sincronización funcione desde ese origen, `Cors:AllowedOrigins` debe incluir `http://localhost:8080` (ya viene configurado en Development).

## Estado de las pruebas

| Estado | Qué | Cómo se verificó |
|---|---|---|
| **Hecho** | Formulario original completo en AppMovil, sin cambios clínicos | Inventario y comparación de campos con la fuente |
| **Hecho** | Service Worker, recarga sin red y búsqueda offline | Chrome headless (Playwright) |
| **Hecho** | Borradores y registros sobreviven a la recarga | Chrome headless |
| **Hecho** | Validación de endpoint: HTTPS obligatorio, localhost permitido, URL normalizada | Chrome headless |
| **Hecho** | Envío exitoso, estado `synced`, reenvío sin duplicar | Chrome headless contra la API en PostgreSQL 17 |
| **Hecho** | Token incorrecto → estado `error` con mensaje, y recuperación al corregirlo | Chrome headless contra la API |
| **Hecho** | Sin conexión: la captura sigue y la sincronización se pospone | Chrome headless |
| **Hecho** | 11 pruebas de integración de la API (contrato, idempotencia, 400/401/422, consultas autorizadas, exportación, CSV e inyección) | `dotnet test` con SQLite |
| **Hecho** | Migración EF Core para PostgreSQL con `jsonb` y marcas de tiempo con zona | Generada y aplicada a PostgreSQL 17 |
| **Hecho** | Dashboard: login, resumen con gráficas, listado, detalle y exportación | `curl` contra PostgreSQL 17 |
| **Hecho** | App publicada en GitHub Pages; funciona offline desde la URL pública (Service Worker activo, recarga sin red) | Chrome headless contra https://zeusred.github.io/Prehospitalaria/ |
| **Pendiente** | Gestión de usuarios (crear y desactivar): la página responde, pero no probé crear ni desactivar | Pendiente de prueba |
| **Pendiente** | Probar en iPhone con Safari y Android con Chrome reales | Requiere dispositivos |
| **Pendiente** | Imagen Docker de la API | No hay Docker en este entorno; el Dockerfile no se ha ejecutado |
| **Hecho** | Mejoras de AppMovil v1.1: configuración plegable, botones tras finalizar, tarjetas de registros, fecha legible | Chrome headless (Playwright): flujo de alta, finalizar y consulta |
| **Hecho** | Compilación Release de la API y 11 pruebas de integración | `dotnet publish` y `dotnet test` |
| **Pendiente** | Despliegue de la API en Render y de la base en Neon (o Supabase) | Requiere tus cuentas; ver [opciones comparadas](DEPLOY_NETLIFY_RENDER_SUPABASE.md#opciones-gratuitas-comparadas-revisado-en-diciembre-de-2026) |
| **Pendiente** | Respaldos restaurables, aviso de privacidad, retención y tokens por dispositivo | Decisiones institucionales |
| **No probado** | Carga concurrente real y límites de tasa en producción | — |
| **No probado** | Pantalla de revisión de atenciones ("pendiente de revisión") | No implementada |

## Estructura

```text
SistemaAtencionPrehospitalaria/
├── README.md · ARQUITECTURA.md · CONTRATO_API.md · DEPLOY_NETLIFY_RENDER_SUPABASE.md · CHANGELOG.md · AUDITORIA_FUENTE.md
├── .github/workflows/pages.yml     # publica AppMovil en GitHub Pages
├── AppMovil/                        # PWA (HTML, CSS y JS sin frameworks)
└── DashboardApi/                    # API + dashboard en un solo proyecto
    ├── DashboardApi.sln
    ├── Dockerfile · render.yaml · NuGet.Config
    ├── src/Prehospitalaria.Web/     # Program.cs, Endpoints, Services, Data, Pages (Razor), wwwroot
    └── tests/Prehospitalaria.Tests/ # pruebas de integración y muestra del contrato
```
