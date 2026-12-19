# Desplegar FirstNet en Render desde una release

## Estado

La preparación de feature/render-release-deploy se integró a develop mediante
la PR #12, con los cuatro jobs de CI aprobados, incluido Docker. Release/1.0.0
se publicó como v1.0.0 mediante la PR #13 a main y se devolvió a develop mediante
la PR #14. La release apunta a 326998920241ecc924115e5d9c6681a3c23b2367.
El servicio Free firstnet-2k6 está Live en https://firstnet-2k6.onrender.com.
React, health, versión/commit y login de admin/alumno contra Atlas están verificados.
Los rangos de salida de Render están autorizados en Atlas. El secreto del deploy
hook y la variable de URL pública están configurados en GitHub Actions. El despliegue automático quedó verificado el 19/12/2026 con v1.0.1:
workflow 50481532403 completo en verde y /api/version devolviendo 1.0.1 con
commit 665efa63b9ce661e1d1a51e98ed186161df6c05b. Login de alumno y ajustes
visuales comprobados en el sitio publicado. Se usa un solo Web Service Free con Docker: React
se compila y copia a wwwroot de ASP.NET Core; la API conserva las rutas /api.

## Archivos

- Dockerfile: compila frontend y backend, ejecuta como usuario sin privilegios.
- .dockerignore: excluye Git, dependencias locales, configuración de desarrollo y secretos.
- render.yaml: servicio Free, rama main, autoDeployTrigger off y health /api/health.
- VERSION: versión SemVer sin v; actualizarla en cada release/hotfix.
- .github/workflows/release.yml: verifica, publica la release y después solicita el deploy.
- .github/scripts/deploy-render.mjs: envía el SHA al hook y espera versión y health correctos.
- /api/version: devuelve version y commit grabados durante la compilación.

## 1. Integrar y preparar la primera release

Integrar la feature a develop por PR con CI verde. Crear release/1.0.0 desde develop,
confirmar VERSION=1.0.0 y abrir PR a main. No crear una release manual desde develop.
Después del merge, el workflow verifica el commit integrado y crea v1.0.0.
La primera publicación puede hacerse antes de configurar Render: si no existe
la variable RENDER_SERVICE_URL, el job desplegar se omite y no se afirma que haya deploy.
Devolver después la misma rama release a develop conforme CONTRIBUTING.md.

## 2. Crear el servicio una sola vez

La cuenta de Render ya existe y usa un login independiente de GitHub.
Se puede conectar https://github.com/pmlerda/FirstNet por Public Git Repository
al crear el Web Service manual, sin usar GitHub para iniciar sesión.
Si se usa la integración GitHub/Blueprint, limitar el acceso a pmlerda/FirstNet.
Después de que main contenga estos archivos, elegir New > Blueprint y seleccionar
el repositorio y render.yaml de main. Revisar que el plan sea Free antes de crear.

También se puede crear un Web Service manual con estas opciones:

| Campo | Valor |
| --- | --- |
| Branch | main |
| Root Directory | Vacío: usar la raíz del repositorio |
| Language/Runtime | Docker |
| Dockerfile Path | ./Dockerfile |
| Plan | Free |
| Auto-Deploy | Off |
| Health Check Path | /api/health |

El servicio puede recibir un nombre o sufijo diferente de firstnet-2k6. Usar siempre
la URL real que muestra Render. Al crearlo se produce un deploy inicial de main;
por eso se espera a que main contenga la primera release.

## 3. Variables del servicio

render.yaml pide las dos conexiones de forma privada (sync:false). Configurar:

| Variable | Valor |
| --- | --- |
| ASPNETCORE_ENVIRONMENT | Production |
| Persistence__Provider | MongoDb |
| Persistence__ApplyMigrations | false |
| Persistence__MongoDb__InitializeDatabase | false |
| Persistence__MongoDb__DatabaseName | FirstNet, salvo que la demo use otro nombre |
| Persistence__MongoDb__CollectionName | Users, salvo que la demo use otro nombre |
| Messaging__Enabled | true |
| Messaging__RabbitMq__QueueName | firstnet.demo.messages |
| ConnectionStrings__MongoDb | Conexión privada de Atlas |
| ConnectionStrings__RabbitMq | Conexión privada AMQPS de CloudAMQP |

Guardar conexiones solo en Render. User Secrets sigue siendo exclusivamente local.
No configurar valores de conexiones como variables de React/VITE ni argumentos Docker.
Las cuentas de la aplicación ya deben existir en Atlas; el arranque no crea usuarios.
En Atlas Network Access, autorizar los rangos de salida del servicio que muestra
Render en Connect > Outbound. Comprobar login y conexión del consumidor.

Render proporciona PORT, RENDER, RENDER_EXTERNAL_HOSTNAME y RENDER_GIT_COMMIT.
No inventar ni sobreescribir estos valores. PORT define la escucha en 0.0.0.0.
El hostname limita AllowedHosts. Render redirige HTTP público a HTTPS y termina TLS;
el salto privado al contenedor es HTTP. Solo cuando RENDER=true, la API trata esa
conexión interna como HTTPS para cookies y CSRF, sin confiar en cabeceras de IP
del visitante. No activar ese modo en un servidor expuesto directamente por HTTP.
El resto de ambientes conserva su política habitual de HTTPS.

## 4. Conectar el workflow de GitHub

En Render, Settings > Deploy > Deploy Hook: copiar la URL secreta.
En GitHub, Settings > Secrets and variables > Actions:

- Secret RENDER_DEPLOY_HOOK_URL: URL secreta completa.
- Variable RENDER_SERVICE_URL: origen público HTTPS real, sin rutas ni parámetros.

La variable activa el job desplegar. Si está configurada y falta el secreto, el
job falla con un mensaje que no expone valores. No se necesita un PAT de GitHub
ni una API key de Render para este método.

Para verificar la primera release después de crear el servicio, volver a ejecutar
el workflow de publicación de esa release (Re-run all jobs). La publicación de
etiqueta/release es idempotente y el deploy vuelve a apuntar al mismo SHA.

## 5. Próximas versiones

feature -> develop -> release/X.Y.Z -> PR a main -> CI -> tag/release -> Render.
En release/hotfix actualizar VERSION para que coincida con el nombre de rama.
El pipeline publica usando GITHUB_TOKEN y agrega desplegar en el mismo workflow:
el evento release generado por ese token no inicia por sí solo otro workflow.

El hook recibe ref=SHA, no el último commit de main. Docker graba ese SHA y VERSION
en el ensamblado. El job espera que /api/version coincida y /api/health responda ok;
un HTTP exitoso del hook por sí solo no se considera un despliegue verificado.
Un fallo de deploy no elimina la GitHub Release ya creada; revisar los logs y
reintentar el job después de corregir la configuración.

## Volver a una versión anterior

En Render, Manual Deploy > Deploy a specific commit y seleccionar el SHA de una
release anterior. Verificar /api/version y /api/health. Auto-Deploy debe seguir Off.
No mover etiquetas ni reescribir main. Los cambios en bases externas no se revierten
al volver a una imagen anterior; esta entrega no agrega migraciones cloud.

## Comprobaciones y límites

La CI agrega Docker - compilacion y arranque: construye la imagen y prueba React,
/api/version y un 404 de API usando InMemory, sin credenciales cloud. El script de
despliegue tiene pruebas de SHA exacto, espera de versión, health y protección del hook.

En Render Free el servicio se suspende por inactividad. Mientras esté detenido no
consume mensajes; al reiniciar se pierden sesiones y el historial en memoria. Las
credenciales públicas de demostración deben revisarse antes de compartir el sitio.

Referencias: [Docker](https://render.com/docs/docker),
[deploy hooks](https://render.com/docs/deploy-hooks),
[servicios web y HTTPS](https://render.com/docs/web-services),
[Blueprints](https://render.com/docs/blueprint-spec).

## Copiar conexiones desde User Secrets

Los valores del JSON pueden contener escapes Unicode: \u002B representa + y
\u0026 representa &. En Render pegar la URI decodificada, no esos caracteres
escritos literalmente, y sin las comillas del JSON. No publicar los valores en
GitHub ni en el chat. En esta configuración se corrigió ese formato en Atlas;
la credencial de CloudAMQP ya estaba bien formada y su consumidor conectó.
