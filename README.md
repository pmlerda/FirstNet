# FirstNet

Trabajo práctico: login con ASP.NET Core 11, React y TypeScript. Arquitectura hexagonal con adaptadores de memoria, SQLite y MongoDB / Atlas. Por defecto funciona sin base de datos.

## Flujo de ramas y versiones

Usamos Git Flow completo: feature/* → develop; release/* → main y develop;
hotfix/* → main y develop (o release activa). develop es la rama predeterminada.
Las versiones se etiquetan como vX.Y.Z después de integrar una release/hotfix en main
y aprobar la CI. Ver [procedimiento y reglas](CONTRIBUTING.md).

La memoria de decisiones e instrucciones está en [AGENTS.md](AGENTS.md).
Los tres repositorios y su configuración están documentados en [backend/README.md](backend/README.md#repositorios-de-usuarios).

## Abrir el proyecto

En Visual Studio Code: Archivo → Abrir carpeta → `/Users/pablo/Source/FirstNet`.

## Ejecutar (dos terminales)

Terminal 1, API:

```bash
cd /Users/pablo/Source/FirstNet/backend
dotnet run --project src/FirstNet.Api/FirstNet.Api.csproj
```

Si la terminal no reconoce `dotnet`, cerrala y abrí una nueva. También podés usar
`/usr/local/share/dotnet/dotnet run --project src/FirstNet.Api/FirstNet.Api.csproj`.

Terminal 2, pantalla:

```bash
cd /Users/pablo/Source/FirstNet/frontend
npm ci
npm run dev
```

Abrí http://localhost:5173. Cuentas demo: `admin/admin` (Administrador) y
`alumno/2k6` (Alumno). Los permisos específicos del alumno están pendientes.
Mantené ambas terminales abiertas. Para detener cada servidor: Control + C.
`npm ci` solo es necesario en la primera ejecución o al cambiar las dependencias.

## Cómo funciona

- `frontend/src/App.tsx`: formulario, pantalla principal autenticada, menú y cierre de sesión.
- `frontend/src/styles.css`: diseño adaptable a celular y escritorio.
- `frontend/src/api.ts`: solicitudes HTTP a la API.
- `frontend/vite.config.ts`: Vite redirige `/api` a http://localhost:5080.
- `backend/src/FirstNet.Api/Program.cs`: composición de dependencias y autenticación HTTP.
- `backend/src/FirstNet.Api/Endpoints`: adaptador de entrada REST.
- `backend/src`: dominio, casos de uso, puertos y adaptadores.
- `backend/tests`: pruebas unitarias y de integración.

Ver [arquitectura y configuración de storage](backend/README.md).

El frontend envía JSON. El backend verifica las credenciales y entrega una cookie
HttpOnly que el navegador envía en las siguientes solicitudes. No se guarda la
contraseña en localStorage. Al actualizar la página se consulta la sesión real.
Los POST requieren un token antifalsificación (CSRF).

## API REST

| Método | Ruta | Resultado |
| --- | --- | --- |
| GET | `/api/health` | Estado de la API |
| GET | `/api/auth/csrf` | Token para los POST; conservar la cookie recibida |
| POST | `/api/auth/login` | JSON `{ "username": "admin", "password": "admin" }` |
| GET | `/api/auth/me` | Usuario actual; 401 si no hay sesión |
| POST | `/api/auth/logout` | Cierra la sesión; requiere autenticación |

En los POST, enviar el token de `/csrf` en el encabezado `X-CSRF-TOKEN`.
Después de iniciar sesión, obtener un token nuevo antes del siguiente POST.

## Verificar

```bash
cd /Users/pablo/Source/FirstNet/backend
dotnet build FirstNet.slnx
dotnet test FirstNet.slnx
cd /Users/pablo/Source/FirstNet/frontend
npm run build
```

Probar: credenciales incorrectas, acceso con admin/admin, actualizar la página,
cerrar sesión y volver a actualizar. `/api/auth/me` debe devolver 401 sin cookie.

## Integración continua

El workflow [FirstNet CI](https://github.com/pmlerda/FirstNet/actions/workflows/ci.yml)
se ejecuta en cada push y pull request, y se puede iniciar manualmente desde Actions.
También verifica que las PR sigan Git Flow.

- Backend: restaura dependencias, compila la solución en Release y ejecuta los tests unitarios y de integración.
- Frontend: instala las dependencias con npm ci, verifica TypeScript y compila React.

Ambos trabajos se ejecutan en paralelo con .NET 11 y Node.js 26. Los tests de
integración usan SQLite temporal, un RabbitMQ temporal y un MongoDB temporal que la CI inicia automáticamente;
no necesitan una cuenta cloud ni credenciales reales.
El frontend todavía no tiene una suite de tests automatizados; su comprobación
actual es la validación de tipos y la compilación. Los resultados se ven en Actions.

## Alcance académico

Credenciales fijas exclusivamente de demostración. La sesión dura 30 minutos
con renovación mientras se usa. Las claves criptográficas viven en memoria:
reiniciar la API invalida las sesiones. Los servidores HTTP son para desarrollo
local; una publicación requiere HTTPS, credenciales reales, provisión de usuarios reales y límites de intentos. Los adaptadores ya almacenan
contraseñas con hash y sal. `npm run preview` permite
revisar la compilación local; no es un servidor para publicar en producción.

## Prueba local con MongoDB Atlas Free

El adaptador `MongoDb` usa MongoDB.Driver y también permite conectar con Atlas.
Para activar Atlas localmente, copiá
`backend/src/FirstNet.Api/appsettings.Development.example.json` como
`backend/src/FirstNet.Api/appsettings.Development.json`. Conservá allí las opciones
de desarrollo y guardá `ConnectionStrings:MongoDb` en User Secrets del proyecto API.
No guardar conexiones reales en el archivo ni subirlas a Git.

En Atlas necesitás un usuario de base de datos y permitir tu IP actual.
El ejemplo selecciona MongoDb sin inicializar el esquema ni crear usuarios.
La base FirstNet/Users debe contener las cuentas que se usarán para el login.
La contraseña del usuario de Atlas es diferente de la credencial de la aplicación.
Solo el repositorio InMemory prepara automáticamente admin/admin y alumno/2k6.
Sin configuración local, sigue usándose ese repositorio en memoria.
Las pruebas de CI no usan Atlas ni sus credenciales.

El proveedor usa `Persistence:Provider=MongoDb`, la sección `Persistence:MongoDb`
y la conexión `ConnectionStrings:MongoDb`. Al actualizar una configuración propia
o variables de entorno, usar estos nombres. La base y los usuarios no cambian.

## Demo de mensajería (Mensajes)

Después del login, Home → Mensajes permite publicar un mensaje y consultar sus enviados y los mensajes de los demás usuarios. React llama a la API; solo .NET se conecta al broker. Nunca se envía la
conexión de CloudAMQP al navegador.

La mensajería está deshabilitada por defecto. Para habilitarla localmente,
configurar `Messaging:Enabled=true`, `Messaging:RabbitMq:QueueName=firstnet.demo.messages`
y `ConnectionStrings:RabbitMq` con la URL AMQPS del broker. Usar User Secrets para la conexión; conservar las opciones no secretas en el
archivo local ignorado `appsettings.Development.json`, nunca credenciales en archivos versionados.
Reiniciar el backend y abrir Home → Mensajes en http://localhost:5173.

La API publica mensajes persistentes con confirmación de RabbitMQ. Un consumidor
en segundo plano los procesa y confirma. Los inválidos o que fallan después de un
reintento van a `firstnet.demo.messages.failed`. Si el broker falla, publicar
responde 503 y el consumidor reintenta la conexión. No se envía nada silenciosamente
a una implementación en memoria.

Las bandejas guardan los últimos 100 mensajes globales en memoria. Enviados
muestra los del usuario actual; Recibidos muestra los de todos los demás, sin
incluir mensajes propios. Se vacía al reiniciar la API y se actualiza cada tres segundos al abrir
Link 2. Es una demostración para una instancia local; todavía no hay historial
persistente ni garantías de procesamiento exactamente una vez.

API: `POST /api/messages/` con JSON `{ "text": "Hola" }` requiere sesión y token
CSRF; devuelve 202 cuando el broker confirma. `GET /api/messages/received` requiere
sesión y devuelve los mensajes consumidos de los demás usuarios.
`GET /api/messages/sent` requiere sesión y devuelve solo los enviados propios.

## Navegación de la cátedra

El sitio muestra Análisis de Sistemas 2k6. Home despliega el menú con Nuestro propósito (portada), Mensajes y
Asistente de la cátedra (próximamente), además de Cerrar sesión. El saludo queda al extremo derecho. Para sumar
opciones al desplegable, editar `navigationItems` en `frontend/src/Navigation.tsx`
y agregar el contenido correspondiente en App. La navegación mantiene la sección
al actualizar y permite usar atrás/adelante del navegador.

La versión simple de Mensajes envía al resto de los usuarios sin distinguir roles.
No persiste mensajes en una base de datos: todos los listados pertenecen a la misma
instancia local y se vacían al reiniciar. El formulario aparece arriba y debajo se
muestran Enviados y Recibidos en dos columnas, apiladas en pantallas pequeñas.

## Conexiones locales con User Secrets

`FirstNet.Api.csproj` incluye `UserSecretsId`. Las claves `ConnectionStrings:MongoDb`
y `ConnectionStrings:RabbitMq` se guardan fuera del repositorio en User Secrets.
ASP.NET Core las carga automáticamente en Development al ejecutar la API con su
perfil local. `appsettings.Development.json` conserva proveedor y opciones de
mensajería, sin las conexiones reales. Cada colaborador configura sus propios
secretos; no se transfieren por Git. User Secrets es para desarrollo y no cifra
los valores. La rotación de las credenciales actuales sigue pendiente.

## Despliegue en Render desde releases

Preparación y pasos de configuración en [docs/RENDER.md](docs/RENDER.md).
React y la API se publican juntos mediante Docker. El workflow de releases puede
desplegar el commit exacto después de publicar la versión; requiere configurar
el servicio de Render, su deploy hook secreto y RENDER_SERVICE_URL.

## Primer laboratorio de IA

La sección Enunciado del TPI consulta Groq mediante AskTpiAssistant y puertos de Application, usando el enunciado como contexto directo, sin RAG.
Configuración y límites en [docs/GROQ.md](docs/GROQ.md). También admite Gemini con historial gestionado por Google; ver [docs/GEMINI.md](docs/GEMINI.md). Las claves se guardan en User Secrets.

La sección **Chat de la cátedra** incorpora un recorrido separado con streaming de Gemini, consultas generales de la materia y controles para detener o reiniciar la conversación. Recorrido por capas y pruebas en [docs/COURSE_CHAT_STREAMING.md](docs/COURSE_CHAT_STREAMING.md).
