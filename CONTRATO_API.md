# Contrato de la API

Base: `https://TU-SERVICIO.onrender.com` (en local: `http://127.0.0.1:5055`). Todas las respuestas son JSON UTF-8 salvo las exportaciones.

## Endpoints

| Método | Ruta | Autenticación | Uso |
|---|---|---|---|
| GET | `/health` | Pública | Estado técnico y conexión a base. No revela secretos. |
| GET | `/api/v1/health` | Pública | Prueba de conexión de la app. No toca la base. |
| POST | `/api/v1/atenciones` | `Authorization: Bearer <Ingest__ApiToken>` | Recibe una atención (idempotente). |
| GET | `/api/v1/atenciones` | Sesión de dashboard (Admin o Consulta) | Lista paginada y filtrada. |
| GET | `/api/v1/atenciones/{id}` | Sesión (Admin o Consulta) | Detalle con todos los campos. |
| GET | `/api/v1/atenciones/export?formato=csv\|json` | Sesión (Admin o Consulta) | Exportación. Queda en auditoría. |
| GET | `/api/v1/dashboard/resumen` | Sesión (Admin o Consulta) | Totales y series para el dashboard. |

## POST /api/v1/atenciones

Cabeceras: `Content-Type: application/json`, `Authorization: Bearer <token>`, `Idempotency-Key: <clientRecordId>` (opcional, informativa).

Cuerpo (ejemplo ficticio; el archivo completo está en `DashboardApi/tests/Prehospitalaria.Tests/Samples/atencion-contrato.json`):

```json
{
  "clientRecordId": "7f1c2a3e-9b4d-4e8a-8c2f-1a2b3c4d5e6f",
  "schemaVersion": 1,
  "usuario": "operador.demo",
  "registradoPor": "Operador Demo (ficticio)",
  "fecha": "2026-12-06",
  "createdAt": "2026-12-06T18:30:00.000Z",
  "datos": {
    "num": "0001",
    "fecha": "2026-12-06",
    "hora": "18:25",
    "nombre": "PACIENTE FICTICIO UNO",
    "edad": "34",
    "sexo": ["Masculino"],
    "urg": ["Amarillo"],
    "triage": ["Médica"],
    "gv": ["Obedece (6)"],
    "gm": ["Espontánea (4)"],
    "go": ["Orientado (5)"],
    "sv_0_1": "96",
    "les": [{ "t": "Contusión", "x": 32.5, "y": 41.0 }]
  }
}
```

Reglas:

- `clientRecordId`: 8 a 64 caracteres (`A-Z a-z 0-9 - _ .`). Lo genera el teléfono una sola vez y no cambia.
- `schemaVersion`: solo `1` en esta versión.
- `usuario` obligatorio (máx. 100). `registradoPor` opcional (máx. 200).
- `fecha` opcional `YYYY-MM-DD`. `createdAt` opcional ISO-8601.
- `datos` obligatorio y objeto. Se guarda **completo**, incluidos campos desconocidos.
- Tamaño máximo del cuerpo: 512 KB (el servidor corta en 1 MB).
- Límite de tasa por IP: 120 solicitudes por minuto (configurable).

### Respuestas

| Código | Cuándo | Cuerpo |
|---|---|---|
| 201 | Registro nuevo | `{"received":true,"id":"UUID-CENTRAL","clientRecordId":"UUID-CLIENTE","receivedAt":"2026-12-06T18:30:00Z","duplicate":false}` |
| 200 | Ya existía ese `clientRecordId` (no se duplica) | Igual, con `"duplicate":true` |
| 400 | JSON mal formado | `{"error":"json_invalido"}` |
| 401 | Falta o es incorrecto el token | — |
| 413 | Cuerpo mayor del límite | `{"error":"payload_demasiado_grande"}` |
| 422 | Validación de campos | `{"error":"validacion","errors":{"schemaVersion":["Versión no soportada. Válidas: 1."]}}` |
| 429 | Demasiadas solicitudes | — |
| 500 | Error interno | `{"error":"error_interno"}` (sin detalles) |

La app solo marca un registro como `synced` si la respuesta es 2xx **y** contiene `received: true` **y** el mismo `clientRecordId`.

## Consultas (dashboard)

`GET /api/v1/atenciones` acepta: `q` (folio, ID o paciente), `desde` y `hasta` (`YYYY-MM-DD`), `urgencia`, `usuario`, `pagina` (≥1) y `tamano` (1 a 100, por defecto 20).

```json
{ "items": [ { "id": "…", "clientRecordId": "…", "folio": "0001", "paciente": "…", "usuario": "…", "fechaAtencion": "2026-12-06", "urgencia": "Amarillo", "triage": "Médica", "receivedAt": "…" } ], "total": 1, "pagina": 1, "tamanoPagina": 20 }
```

`GET /api/v1/atenciones/{id}` devuelve los metadatos y `datos` completo.

Exportación: `/api/v1/atenciones/export?formato=csv` o `formato=json`, mismos filtros, máximo 5000 registros. El CSV incluye solo columnas de resumen; el JSON incluye `datos` completo. Cada exportación se registra en la tabla de auditoría con el usuario y el número de registros, sin contenido clínico.

## Estados de sincronización (app móvil)

`pending` → `sending` → `synced`, o `error` (con reintento). Al arrancar, los `sending` que quedaron por un cierre inesperado vuelven a `pending`. Los errores aplican backoff exponencial de 30 s hasta 1 h para el reintento automático; el botón manual reintenta todo.
