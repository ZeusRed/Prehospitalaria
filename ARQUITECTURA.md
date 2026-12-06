# Arquitectura

```text
TELÉFONO (Android / iPhone) — PWA instalada desde GitHub Pages
┌──────────────────────────────────────────────┐
│ AppMovil: HTML + CSS + JS (sin frameworks)   │
│ Formulario clínico original (sin cambios)    │
│ Service Worker: app shell offline            │
│ IndexedDB: drafts + records                  │
│ Configuración de endpoint y token            │
│ Cola de sincronización con backoff           │
└───────────────────┬──────────────────────────┘
                    │ HTTPS · JSON · Bearer token
                    │ POST /api/v1/atenciones
                    ▼
┌──────────────────────────────────────────────┐
│ DashboardApi: ASP.NET Core 10 (Render)       │
│ API REST + dashboard Razor Pages             │
│ Identity (cookies) · roles · rate limiting   │
│ EF Core (PostgreSQL)                         │
└───────────────────┬──────────────────────────┘
                    │ Npgsql · SSL
                    ▼
            PostgreSQL (Supabase Free)
```

## Decisiones

| Decisión | Motivo |
|---|---|
| PWA y no APK/IPA | Sin cuentas de tienda ni firma. Android e iOS la instalan desde el navegador. Capacitor queda como paso futuro si hace falta acceso nativo. |
| GitHub Pages para la app | Gratuito, HTTPS y sin configuración extra. Netlify queda como alternativa con `netlify.toml`. |
| Formulario original sin reescribir | La fuente de verdad clínica es el HTML original. Se conservaron marcado, campos y cálculos. |
| `datos` como JSONB completo + columnas indexables | Conserva campos desconocidos (evolución compatible) y permite filtrar rápido. |
| Idempotencia por `clientRecordId` | Un reenvío nunca duplica. Un índice único en base de datos lo garantiza aunque lleguen dos envíos a la vez. |
| Estado `synced` solo con confirmación del servidor | Un HTTP 200 sin confirmación no basta. Se valida `received` y `clientRecordId`. |
| Dashboard en Razor Pages del mismo proyecto que la API | Una sola unidad desplegable, sin CORS para el dashboard. |
| Gráficas con HTML/CSS | Sin librerías externas ni scripts remotos. |
| Token de dispositivo por configuración | Simple y suficiente para el prototipo. Falla cerrado: sin token, la API rechaza todo. |
| Migraciones fuera del arranque por defecto | Evita cambios de esquema accidentales en producción. |

## Seguridad

- Secretos solo por variables de entorno. Ningún secreto en Git, HTML ni `appsettings` versionado.
- CORS limitado a `Cors__AllowedOrigins`, sin credenciales.
- Cookies `HttpOnly`, `SameSite=Strict`, `Secure` fuera de desarrollo. Bloqueo de cuenta tras 5 intentos fallidos.
- Autorización en el servidor por rol (`Admin`, `Consulta`). `Capturista` existe para el modelo de roles pero no tiene acceso al dashboard.
- Cabeceras: CSP, `X-Frame-Options: DENY`, `nosniff`, `Referrer-Policy`, `Cache-Control: no-store` en `/api`.
- Logs sin contenido clínico: solo estados HTTP e identificadores.
- Exportaciones auditadas.

## Offline

- El Service Worker precarga el app shell. Las respuestas de `/api/` nunca se cachean.
- La captura, los borradores y la búsqueda funcionan sin red después de la primera carga online.
- El reintento se dispara al abrir la app, al volver la red y con el botón manual. No depende de Background Sync, que Safari no garantiza.

## Limitaciones conocidas

- Render Free duerme el servicio; la primera conexión tarda cerca de 1 minuto.
- Supabase Free pausa proyectos inactivos y no incluye respaldos automáticos.
- `X-Forwarded-For` se confía tal como lo envía la plataforma: el límite por IP es orientativo.
- La pantalla de revisión de atenciones (estado "pendiente de revisión") no está implementada.
