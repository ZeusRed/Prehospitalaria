# Auditoría de la fuente

Fuentes revisadas: `Atencion_prehospitalaria_PWA/index.html` (63 KB, igual a `Atencion_prehospitalaria_offline_v2.html` salvo tres líneas de cabecera PWA), `sw.js`, `manifest.webmanifest` e iconos. El archivo `logo.jpeg` está en `Prehospitalaria/`.

No se encontraron `Plan_integral_atencion_prehospitalaria_offline.md` ni el ZIP de referencia dentro de la carpeta de trabajo; la lógica se tomó del HTML.

## Inventario del formulario

### Campos de texto (`data-k`)

| Campo | Sección | Tipo |
|---|---|---|
| `num` | Datos de la atención (folio) | Texto |
| `fecha`, `hora` | Datos de la atención | Fecha y hora (botón "Ahora") |
| `nombre`, `edad`, `peso` | Paciente | Texto |
| `alerg`, `meds`, `pat`, `alim`, `evento` | Antecedentes y evento | Texto |
| `gh_0`…`gh_3`, `gp_0`…`gp_3` | Glasgow: hora y puntaje de cada medición | Automático (botón de medición) |
| `sv_{r}_{j}` (4 tomas × 6 campos) | Signos vitales: hora, FC, FR, TA, Temp., SpO₂ | Texto (generado por JS) |

### Opciones con chips (`data-g`)

| Campo | Opciones |
|---|---|
| `sexo` | Masculino, Femenino, Otro |
| `sang` | A+, A−, B+, B−, AB+, AB−, O+, O− |
| `urg` | Rojo, Amarillo, Verde, Negro |
| `triage` | Médica, Trauma |
| `gv` (ocular) | Espontánea (4), Orden verbal (3), Dolor (2), Sin respuesta (1) |
| `gm` (motora) | Obedece (6), Ubica el dolor (5), Aleja del dolor (4), Decorticación (3), Decerebración (2), Sin respuesta (1) |
| `go` (verbal) | Orientado (5), Confuso (4), Palabras inapropiadas (3), Ruidos incomprensibles (2), Sin respuesta (1) |
| `ltipo` | Contusión, Herida, Quemadura, Fractura, Esguince (tipo de lesión) |

### Otros controles

- Mapa corporal frente/espalda: marcado de lesiones por toque, con colores por tipo y lista para quitar. Guarda `les` como `{t, x, y}`.
- Glasgow: total automático `gv + gm + go`, aviso si faltan respuestas, y hasta 4 mediciones con hora.
- Resumen clínico generado en texto y botón de impresión.
- Registros: nuevo, limpiar, finalizar, búsqueda, descarga individual, concentrado JSON.

## Verificación de la lógica de Glasgow

Las escalas coinciden con la escala de Glasgow (E 1–4, V 1–5, M 1–6; total 3–15). La suma usa el número entre paréntesis de cada opción. **No se encontró ningún error demostrable**, por lo que no se modificó la lógica.

## Hallazgos y cambios

| # | Hallazgo en la fuente | Impacto | Cambio en AppMovil |
|---|---|---|---|
| 1 | **No registra el Service Worker** (`navigator.serviceWorker.register` no aparece). | La app no funciona offline al abrirla desde el icono. | Se registra `sw.js` al cargar. Verificado en Chrome: recarga sin red. |
| 2 | Google Fonts (`fonts.googleapis.com`) se carga en cabecera. | Dependencia remota: rompe el modo offline en la primera carga sin red. | Se elimina. La tipografía cae a la del sistema. |
| 3 | `syncRecord` marca `synced` con **cualquier** 2xx. | Un servidor que responda 200 con otro contenido se contaría como sincronizado. | Solo `synced` si `received: true` y el mismo `clientRecordId`. |
| 4 | El endpoint de prueba usa `OPTIONS` sobre la URL de envío. | No valida nada útil ni prueba la API. | Prueba `GET /api/v1/health`. Sin datos clínicos. |
| 5 | Sin timeout, sin backoff y sin control de envíos simultáneos. | Reintentos agresivos y posibles duplicados. | Timeout de 20 s, backoff de 30 s a 1 h, bandera por registro y bandera de lote. |
| 6 | Un registro interrumpido en `sending` quedaba bloqueado. | Nunca se reintentaba. | Al arrancar, `sending` vuelve a `pending`. |
| 7 | El endpoint se guardaba como URL completa sin normalizar. | Dos convenciones posibles. | Se guarda la URL base; se acepta también la URL completa y se normaliza. Solo HTTPS, salvo localhost. |
| 8 | Los chips se guardan como **arreglos** (`urg: ["Rojo"]`). | Un filtro por texto fallaría. | La API los une como texto en las columnas indexables y conserva el arreglo original. |
| 9 | `crypto.randomUUID` puede faltar y el respaldo genera `atn-…`. | El identificador no sería un UUID estricto. | La API acepta identificadores de 8 a 64 caracteres seguros. |
| 10 | Contadores sin separar errores. | No cumple "con error". | Contador de registros con error. |

Todos los demás campos, cálculos, validaciones y la interacción del mapa corporal se conservaron tal como estaban.

## Cambios de estructura

- `index.html`: cabecera PWA y logo institucional (`assets/logo.jpeg`) en lugar del icono genérico. El formulario se conserva.
- `css/app.css`: estilos originales y pequeños ajustes de estado.
- `js/config.js`, `js/db.js`, `js/sync.js`, `js/app.js`: separación de responsabilidades. `app.js` conserva la lógica original.
- `sw.js`: versionado (`v2`), caché sin API, navegación con respaldo offline.
- `manifest.webmanifest`: rutas de iconos actualizadas y metadatos de Apple en `index.html`.
- `offline.html`: página de respaldo.

## Pendiente

- Probar en iPhone con Safari y en Android con Chrome reales (no disponibles en este entorno).
- Confirmar con la institución el uso del logotipo, el aviso de privacidad y la retención de datos.
