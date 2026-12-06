# AppMovil

PWA de captura prehospitalaria. Funciona sin conexión después de la primera carga online.

## Instalar en el teléfono

**Android (Chrome):** abrir la URL de la app → menú ⋮ → **Instalar aplicación** (o *Añadir a pantalla de inicio*).

**iPhone (Safari):** abrir la URL **en Safari** → botón Compartir → **Añadir a pantalla de inicio**. En iOS solo Safari instala PWA.

La app no se descarga desde App Store ni Google Play, ni como APK o IPA. Es una web instalable.

## Usar

1. Abrir la app desde el icono y, la primera vez, con internet.
2. Crear la cuenta local del operador (se guarda en el teléfono).
3. Capturar la atención. Cada cambio se guarda como borrador.
4. Al finalizar, el registro se guarda en el teléfono **antes** de cualquier envío. Aparece en *Registros guardados* con su estado.
5. **Configuración de sincronización:** escribir la URL base del servidor, el token si lo pide el servidor, guardar y pulsar **Probar conexión**.
6. **Enviar todos** o **Subir este registro**. Los pendientes también se envían al abrir la app o al recuperar la red.

Estados: *Pendiente*, *Sincronizado*, *Error · pendiente* (con el motivo y reintento automático con espera creciente).

## Límites importantes

- Los datos viven en el navegador del teléfono (IndexedDB). Si se borran los datos del sitio, se pierden. **Exporta un respaldo JSON con frecuencia** (botón *Exportar concentrado JSON*).
- Un registro no se borra al sincronizarse.
- El servidor gratuito puede tardar cerca de un minuto en despertar.

## Actualizar la app

Cualquier cambio en los archivos exige subir `VERSION` en `sw.js` para que los teléfonos descarguen la nueva versión. Los registros no se borran al actualizar.

## Archivos

- `index.html`: formulario original, cabecera PWA y logo.
- `js/config.js`: URL base, token y prueba de conexión.
- `js/db.js`: IndexedDB (`drafts`, `records`).
- `js/sync.js`: envío idempotente, validación de respuesta, backoff y bloqueo de envíos simultáneos.
- `js/app.js`: lógica del formulario original y registros.
- `sw.js`: Service Worker. `manifest.webmanifest`: instalación.
- `offline.html`: respaldo si la navegación falla sin red.
- `netlify.toml`: cabeceras si se publica en Netlify.

## Probar en local

```bash
python3 -m http.server 8080
```

El Service Worker requiere `localhost` o HTTPS.
