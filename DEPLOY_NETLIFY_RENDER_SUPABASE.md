# Despliegue gratuito (prototipo)

Opción elegida para empezar sin pagar:

| Pieza | Servicio gratuito | Qué se publica |
|---|---|---|
| App móvil (PWA) | **GitHub Pages** (recomendado, lo que pediste) o Netlify | Carpeta `AppMovil` |
| API + dashboard | **Render Free** (Web Service Docker) | Carpeta `DashboardApi` |
| Base de datos | **Supabase Free** (PostgreSQL) | Solo la cadena de conexión, sin archivos |

> **Advertencia:** esto es para demostración y pruebas con **datos ficticios**. No usar con datos reales de pacientes sin controles institucionales, respaldos probados, aviso de privacidad y revisión profesional y jurídica.

## Límites de los planes gratuitos (verificar antes de publicar)

- **Render Free:** el servicio se duerme tras 15 minutos sin tráfico; el primer acceso tarda cerca de 1 minuto. El disco es efímero: no guardar nada ahí. Fuentes: [render.com/free](https://render.com/free), [comunidad de Render](https://community.render.com/t/do-web-services-on-a-free-tier-go-to-sleep-after-some-time-inactive/3303), [guía de hosting Docker gratuito](https://xcloud.host/best-free-docker-hosting/index.md).
- **Supabase Free:** 500 MB de base de datos, hasta 2 proyectos activos y **pausa tras una semana sin actividad**. Sin backups automáticos en el plan gratuito. Fuentes: [guía de límites 2026](https://dev.to/mahdi_benrhouma_fe1c6005/supabase-free-tier-limits-in-2026-what-you-actually-get-and-when-you-will-hit-them-4mhe).
- Las cifras anteriores vienen de fuentes de terceros consultadas en diciembre de 2026. Comprobarlas en las páginas oficiales de precios antes de desplegar.

---

## Opciones gratuitas comparadas (revisado en diciembre de 2026)

Revisión hecha con búsqueda web y fuentes de terceros. **Confirmar en las páginas oficiales antes de contratar o desplegar**, porque los planes cambian.

### Servicio para la API y el dashboard

| Opción | Límite gratuito relevante | Riesgo para este proyecto | Recomendación |
|---|---|---|---|
| **Render Free** (Docker) | 750 h de instancia al mes por espacio de trabajo. Se duerme tras 15 min sin tráfico; el primer acceso tarda cerca de 1 min. Disco efímero. Fuente: [render.com/docs/free](https://render.com/docs/free) | Arranque lento. Sin disco persistente (no guardar archivos ahí). | **Recomendada.** Ya tiene `render.yaml` y `Dockerfile` listos. |
| **Koyeb Free** | Un servicio gratuito por organización: 512 MB RAM, 0.1 vCPU, 2 GB SSD; se duerme tras 1 h sin tráfico. Fuente: [koyeb.com/docs/faq/pricing](https://www.koyeb.com/docs/faq/pricing) y [comparativa de terceros](https://snapdeploy.dev/blog/free-docker-hosting-2026-platforms-compared) | Una fuente de terceros indica que pide tarjeta para evitar abuso; no lo pude confirmar en la página oficial. Fue adquirida por Mistral AI en febrero de 2026. | Alternativa. Verificar si pide tarjeta antes de elegirla. |
| **Google Cloud Run** | Capa gratuita mensual (en instancias con facturación por instancia, según su página de precios: 240 000 vCPU-s y 450 000 GiB-s). Fuente: [cloud.google.com/run/pricing](https://cloud.google.com/run/pricing) | Requiere una cuenta de facturación activa. No confirmé si pide tarjeta para el plan gratuito. Más pasos de configuración. | Solo si ya usan Google Cloud. |

### Base de datos PostgreSQL

| Opción | Límite gratuito relevante | Riesgo para este proyecto | Recomendación |
|---|---|---|---|
| **Neon Free** | 1 GB de almacenamiento por proyecto; 100 CU-h de cómputo al mes; se suspende tras 5 min sin uso y **no borra los datos**. Fuente: [neon.com/faqs/free-plan-limits-and-quotas](https://neon.com/faqs/free-plan-limits-and-quotas) | Al despertar tarda unos segundos. Requiere SSL. | **Recomendada.** No se pausa a la semana como Supabase. |
| **Supabase Free** | 500 MB; hasta 2 proyectos activos; **se pausa tras una semana sin actividad**. | Hay que reactivarla a mano si queda pausada. | Alternativa ya documentada en los pasos 1 y 3. |
| **Render PostgreSQL Free** | 1 GB. **Expira a los 30 días** desde su creación (la fuente de 90 días está desactualizada). Fuente: [render.com/docs/free](https://render.com/docs/free) | Si no se actualiza a un plan de pago, Render **borra la base** tras 14 días de gracia. | **No recomendada** para datos que deben conservarse. |

### Qué elegir

- **Servicio:** Render Free, por ser la opción ya preparada en el repositorio.
- **Base de datos:** Neon Free. Si se prefiere mantener lo ya documentado, Supabase Free funciona, pero hay que reactivarla si se pausa.
- **Advertencia:** ninguna de estas opciones es para datos reales de pacientes sin revisión institucional. Los planes gratuitos no ofrecen respaldos automáticos garantizados ni acuerdos de tratamiento de datos.

### Cadena de conexión con Neon

Copiarla desde el panel de Neon (**Connect**). Formato para Npgsql:

`Host=ep-XXXX.REGION.aws.neon.tech;Database=neondb;Username=USUARIO;Password=CLAVE;SSL Mode=Require;Trust Server Certificate=true`

Guardarla solo en la variable `ConnectionStrings__Default` de Render, nunca en Git.

## Paso 1. Base de datos (Supabase)

1. Crear un proyecto en Supabase (plan Free) y guardar la contraseña de la base.
2. En **Project Settings > Database**, copiar la cadena **Session pooler** (compatible con IPv4, que es lo que usa Render Free). Tiene esta forma:
   `Host=aws-0-REGION.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.REFERENCIA;Password=TU_CLAVE;SSL Mode=Require;Trust Server Certificate=true`
3. Verificar que el modo de conexión sea compatible con tu red antes de seguir (la conexión directa puede requerir IPv6).

No hace falta crear tablas a mano: la API aplica las migraciones EF Core (ver paso 3, variable `Database__MigrateOnStartup`).

## Paso 2. Subir el código a GitHub

Estructura recomendada del repositorio: la carpeta `SistemaAtencionPrehospitalaria` como raíz.

```bash
cd SistemaAtencionPrehospitalaria
git init -b main
git add .
git commit -m "Sistema de atención prehospitalaria: app móvil y API"
gh repo create TU_USUARIO/prehospitalaria --public --source . --push
```

> Si el repositorio es privado, GitHub Pages puede requerir un plan de pago; en ese caso usar un repositorio público (no contiene datos de pacientes) o Netlify.

**Estado actual:** repositorio publicado en https://github.com/ZeusRed/Prehospitalaria (público). Se fusionó con el historial de la PWA anterior, sin sobrescribirlo.

## Paso 3. API y dashboard (Render)

1. En Render: **New > Blueprint** (o **New > Web Service** con runtime **Docker**). Si la raíz del repositorio es `SistemaAtencionPrehospitalaria`, fijar **Root Directory = `DashboardApi`**.
2. Variables de entorno (en el panel de Render, nunca en Git):

| Variable | Valor | Notas |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` | Obligatorio |
| `Database__Provider` | `Postgres` | |
| `ConnectionStrings__Default` | cadena de Supabase del paso 1 | Secreto |
| `Database__MigrateOnStartup` | `true` **solo en el primer despliegue** | Después volver a `false` |
| `Ingest__ApiToken` | token largo y aleatorio (32+ caracteres) | Secreto. Lo mismo se escribe en la app móvil |
| `Cors__AllowedOrigins` | `https://TU_USUARIO.github.io` | Sin barra final. Origen exacto de la app |
| `Seed__AdminUser` | usuario administrador inicial | Solo se usa si no existe ningún admin |
| `Seed__AdminPassword` | mínimo 12 caracteres | Secreto |

Generar un token aleatorio en la terminal: `openssl rand -hex 32`

3. Desplegar. Comprobar `https://TU-SERVICIO.onrender.com/api/v1/health` → `{"status":"ok",...}`.
4. Tras el primer arranque con migraciones, poner `Database__MigrateOnStartup = false` y redeplegar.
5. Entrar a `https://TU-SERVICIO.onrender.com/Account/Login` con el administrador inicial.

Health check de Render: `/api/v1/health`. Si el repositorio no está en Render, el `Dockerfile` también funciona en cualquier host que ejecute contenedores.

## Paso 4. App móvil (GitHub Pages)

1. En GitHub: **Settings > Pages > Build and deployment > Source = GitHub Actions**.
2. Hacer `push` a `main`. El flujo `.github/workflows/pages.yml` publica la carpeta `AppMovil`.
3. La app queda en `https://TU_USUARIO.github.io/prehospitalaria/` (ajustar al nombre del repositorio).

**Lecciones del primer despliegue (ZeusRed/Prehospitalaria):**
- Activar Pages **antes** del primer push. Si el workflow corre primero, falla en `configure-pages`. Se puede activar por API con `POST /repos/{dueño}/{repo}/pages` y `{"build_type":"workflow"}`.
- Relanzar un run fallido (`rerun`) puede no reutilizar el artefacto y fallar en `deploy-pages` con "No artifacts named github-pages". En ese caso lanzar un run nuevo con `workflow_dispatch` (`POST .../actions/workflows/pages.yml/dispatches`).
- Verificado: https://zeusred.github.io/Prehospitalaria/ responde 200, el Service Worker queda activo y la app carga sin red.
4. Confirmar que `Cors__AllowedOrigins` en Render contiene `https://TU_USUARIO.github.io`. Sin esto, la prueba de conexión fallará por CORS.

**Alternativa Netlify:** arrastrar la carpeta `AppMovil` a Netlify Drop, o conectar el repositorio con *Base directory* vacío y *Publish directory* `AppMovil`. El archivo `AppMovil/netlify.toml` ya incluye las cabeceras.

## Paso 5. Instalar la app en el teléfono

- **Android (Chrome):** abrir la URL → menú ⋮ → **Instalar aplicación**.
- **iPhone (Safari):** abrir la URL → botón Compartir → **Añadir a pantalla de inicio**. Debe abrirse desde Safari.
- No es APK ni IPA y no está en las tiendas. Ver `AppMovil/README.md`.

## Paso 6. Configurar y probar la conexión desde la app

1. Abrir la app, iniciar sesión local y entrar a **Configuración de sincronización**.
2. Escribir la URL base: `https://TU-SERVICIO.onrender.com`.
3. Escribir el token de dispositivo (`Ingest__ApiToken`) si el servidor lo exige.
4. **Guardar configuración** (no envía nada) → **Probar conexión**.
5. Estados posibles: conectado, sin conexión, servidor no disponible, posible error CORS, token rechazado.
6. **Enviar todos** o **Subir este registro**. Los registros que no se envían siguen guardados en el teléfono.

## Verificación final

| Comprobación | Resultado esperado |
|---|---|
| `/api/v1/health` | 200 `status: ok` |
| `/health` | 200 con `db: ok` |
| POST con token correcto | 201 `received: true` |
| Mismo POST otra vez | 200 `duplicate: true`, sin fila nueva |
| POST sin token | 401 |
| Login del dashboard | Resumen con gráficas |
| Redeploy en Render | Los datos siguen en Supabase |

## Qué falta para uso real (no cubierto por este plan)

- Respaldos restaurables y pruebas de restauración.
- Aviso de privacidad, política de retención y acuerdos de tratamiento de datos.
- Tokens por dispositivo (hoy hay un token compartido para el prototipo).
- Plan de continuidad: el plan gratuito puede pausar o dormir el servicio.
- Revisión de seguridad independiente.
