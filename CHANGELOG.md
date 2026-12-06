# Changelog

## 1.1.3 — 2026-12-06

### AppMovil
- Signos vitales en tarjetas por toma (antes una tabla que no cabía en teléfono). Hora a todo el ancho; campos de dos columnas.
- Presión arterial acepta formato `120/80` con teclado de texto.
- Service Worker `v7`.

## 1.1.2 — 2026-12-06

### AppMovil
- Bloque principal con **Finalizar registro** y **Crear nuevo registro** siempre visibles.
- Sección aparte **Otras acciones** con actualizar resumen, imprimir, simular sin conexión y borrar todo.
- Service Worker `v5`.

## 1.1.1 — 2026-12-06

### AppMovil
- Botones de finalizar reacomodados: **Finalizar** a todo el ancho, acciones secundarias en fila y **Borrar todo** separado.
- Sin endpoint configurado o sin conexión se ocultan **Intentar subir pendientes** y **Subir este registro**. Los botones que funcionan sin red (finalizar, actualizar resumen, imprimir) siguen visibles.
- Service Worker `v4`.

## 1.1.0 — 2026-12-06

### AppMovil
- Configuración de sincronización en un bloque plegable (**Registros guardados → Configuración de sincronización (avanzado)**), cerrado por defecto.
- Tras finalizar un registro: botones **Crear nuevo registro** y **Ver registros guardados**.
- Registros guardados como tarjetas con paciente, folio, fecha y hora, edad, peso, sexo, sangre, urgencia y triage. El estado de sincronización va en cada tarjeta.
- Campos de fecha y hora sin texto cortado.
- Service Worker `v3`.

### Documentación
- Comparación de opciones gratuitas para desplegar la API (Render, Koyeb, Google Cloud Run) y la base de datos (Neon, Supabase, Render PostgreSQL), con sus límites y riesgos.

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

### Publicación
- Repositorio: https://github.com/ZeusRed/Prehospitalaria (fusionado con la PWA anterior, sin sobrescribir).
- App publicada en GitHub Pages: https://zeusred.github.io/Prehospitalaria/ (verificada offline).

### Pendiente
- Pruebas en dispositivos reales iOS y Android.
- Imagen Docker no construida en este entorno.
- Pantalla de revisión de atenciones.
