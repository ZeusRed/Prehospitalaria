# Changelog

## 1.0.0 — 2026-12-06

### AppMovil
- Formulario clínico original conservado (campos, chips, signos vitales, Glasgow y mapa corporal).
- Service Worker registrado (antes no lo estaba) y versionado (`v2`); caché del app shell sin API.
- Eliminada la dependencia de Google Fonts.
- Sincronización: `synced` solo con confirmación del servidor; timeout; backoff; bloqueo de envíos simultáneos; recuperación de envíos interrumpidos.
- Configuración de endpoint con URL base normalizada, token opcional y prueba de conexión con `GET /api/v1/health`.
- Logo institucional en cabecera y pantalla de acceso.
- Contadores: total, pendientes, con error y sincronizados.

### DashboardApi
- API ASP.NET Core 10: `POST /api/v1/atenciones` idempotente, consultas, detalle, exportación CSV/JSON y resumen.
- Dashboard Razor Pages: login, resumen con gráficas, listado con filtros y paginación, detalle, usuarios (Admin).
- Persistencia EF Core con PostgreSQL (`jsonb` para el payload) y SQLite solo en desarrollo.
- Seguridad: token de dispositivo, roles, CORS restringido, límites de tasa, bloqueo de cuenta, cabeceras de seguridad, auditoría de exportaciones.
- Pruebas de integración (11).
- Dockerfile, blueprint de Render y guía de despliegue gratuito.

### Pendiente
- Pruebas en dispositivos reales iOS y Android.
- Imagen Docker no construida en este entorno.
- Pantalla de revisión de atenciones.
