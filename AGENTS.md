# Memoria e instrucciones del proyecto FirstNet

## Contexto

Trabajo práctico UTN para aprender .NET y desarrollo web. Comunicarse en español
con explicaciones sencillas. Stack actual: ASP.NET Core 11, C#, React 19 con
TypeScript y Vite. Usuarios demo admin/admin (Administrador) y alumno (Alumno); contraseña demo de alumno indicada en README.

## Arquitectura acordada

Backend hexagonal en backend/src: FirstNet.Domain, FirstNet.Application,
FirstNet.Infrastructure y FirstNet.Api. Los puertos, incluido IUserRepository,
pertenecen a Application. Domain y Application no dependen de frameworks de
persistencia ni HTTP. API compone las implementaciones por inyección de dependencias.

Las implementaciones de usuarios van en FirstNet.Infrastructure/Repository
(Repository con R mayúscula), cada una en su propia carpeta: InMemory, Sqlite y
MongoDb. El proveedor predeterminado sigue siendo InMemory. MongoDb usa
MongoDB.Driver y se conecta a MongoDB Atlas o a un servidor MongoDB.
No guardar cadenas de conexión ni secretos reales en archivos versionados.
Usar hashes con sal para contraseñas y no reemplazar usuarios existentes al sembrar.

## Git y entrega

GitHub: pmlerda/FirstNet. develop es la rama predeterminada; main contiene versiones
estables. Git Flow completo: feature/* desde develop y PR a develop;
release/X.Y.Z desde develop y PRs a main y develop; hotfix/X.Y.Z desde main y PRs
a main y develop, o a una release activa. Conservar merge commits. No hacer pushes
directos a develop/main. Ver CONTRIBUTING.md para el procedimiento de versiones.
Las próximas PR hacia develop y main requieren revisión y aprobación explícita de Pablo
(pmlerda). No habilitar auto-merge ni fusionar una PR por el solo hecho de publicarla
o de que la CI pase. Esperar su autorización para el merge y CI verde.

GitHub Free con este repositorio privado no aplica protecciones de ramas; no
cambiar la visibilidad ni contratar un plan sin petición explícita. La CI valida
recorridos, backend, tests y frontend. La publicación de versiones verifica el merge
y etiqueta vX.Y.Z; no despliega la web.

## Verificación

Desde backend: dotnet build FirstNet.slnx --configuration Release y
dotnet test FirstNet.slnx --configuration Release --no-build.
Desde frontend: npm ci y npm run build.
Desde la raíz: node --test .github/scripts/*.test.mjs.
Los tests Mongo usan FIRSTNET_TEST_MONGODB y una base temporal por test.
La CI levanta MongoDB 8.0; la conexión real a Atlas se verifica por separado. Sin esa variable se omiten explícitamente esas integraciones locales.

## Decisiones de alcance

Las conversaciones sobre AWS, Azure y hosting fueron exploratorias; no se
autorizaron despliegues. Atlas y CloudAMQP fueron creados por el usuario y sus
conexiones se usan en desarrollo local. No crear recursos cloud adicionales por
implementar un adaptador. Service Bus no está implementado.
Mantener actualizada esta memoria y los README cuando cambien estas decisiones.

## Prueba local con Atlas

El usuario eligió MongoDB Atlas Free como primer destino, con frontend y API
locales. En feature/atlas-local, appsettings.Development.json selecciona el
adaptador MongoDb (MongoDB.Driver), inicializa FirstNet/Users y siembra admin
solo en Development. La conexión real se conserva temporalmente en ese archivo local para la demo,
excluido de Git mediante .gitignore. Se versiona solo un ejemplo sin credenciales.
El usuario indicó que cambiará la contraseña posteriormente. Pendiente retirar
la credencial del archivo y pasarla a User Secrets al realizar esa rotación.
Conectividad real con Atlas verificada: el backend arrancó en Development,
la inicialización finalizó y health, login admin/admin y consulta de sesión
respondieron HTTP 200. API local: http://localhost:5080.

## Pantalla autenticada

Después del login se muestra Home como acceso directo y un menú desplegable
con Link 2 y Link 3, más Cerrar sesión. Home invita a colaborar en el GitHub del proyecto;
el repositorio sigue privado, por eso se aclara pedir acceso a la cátedra.
Link 2 contiene la demo de mensajería; Link 3 sigue como sección de ejemplo. El login muestra Cátedra Análisis de
Sistemas 2k6; se retiraron la marca FirstNet y las credenciales demo visibles.
La PR #3 fue publicada y fusionada a develop con CI verde por autorización puntual
del usuario. Esa autorización ya se completó y no se extiende a futuras PR.
Conservar la configuración real de Atlas solo en local.

## Bitácora de trabajo

Mantener BITACORA.md como lista breve con dos secciones: Pendientes y Done.
Al completar una tarea verificada, moverla a Done, marcar [x], tachar el texto con
~~ y agregar Done junto a la fecha real de finalización en formato DD/MM/AAAA.
El usuario no quiere registro diario, relatos de jornadas ni explicaciones largas.
No inventar fechas ni marcar tareas terminadas sin verificarlas. La próxima sesión
debe comenzar revisando la bitácora. No registrar secretos.

## Próximos objetivos acordados

Ver BITACORA.md: cambiar contraseña de admin de la aplicación; crear alumno con
contraseña inicial de demostración (ver README); publicar en hosting gratuito priorizando
sin tarjeta; integrar publicación y consumo con un broker gratuito (RabbitMQ u otro
por elegir); proteger develop y main contra borrado, force push y push directo, exigir CI
y aprobación personal de Pablo y deshabilitar auto-merge. Son pendientes, no una
orden de ejecutar todos ahora. No se modificaron todavía las reglas de GitHub.

## Chat académico con IA por investigar

El usuario quiere una sección de chat para que alumnos consulten el material de
la cátedra. Registrar como objetivo pendiente en BITACORA.md; todavía no elegir
ni contratar un modelo o proveedor. Evaluar alternativas gratuitas/locales y un
prototipo RAG que recupere material relevante, cite sus fuentes y reconozca cuando
no haya información suficiente. Respetar la arquitectura hexagonal y no enviar
material a un proveedor externo ni publicar documentos por solo planificarlo.

## Protección de ramas: revisión del 14/12/2026

El usuario pidió activar protecciones en develop y main. GitHub confirma que el
repositorio sigue privado, auto-merge está deshabilitado y los rulesets devuelven
403: se necesita GitHub Pro o hacerlo público. La elección de visibilidad/plan
está pendiente del usuario; no se cambiaron estas opciones ni se activaron reglas.
Reglas previstas: PR obligatoria, CI verde, aprobación de Pablo, invalidación de
aprobaciones ante cambios, bloqueo de borrado y force push y sin bypass.
Resolver el caso de las PR propias, que no admiten autoaprobación, antes de exigir
una revisión que bloquee el trabajo del único administrador.

## Cuenta alumno: 14/12/2026

El usuario corrigió el nombre solicitado: alumno, no guest ni invitado. La cuenta
usa rol Alumno y contraseña de demostración indicada en README. Se crea en memoria
y, con SeedDemoUser, en SQLite y MongoDB; la inicialización no modifica cuentas
existentes. Se comprobaron login, sesión y logout de admin y alumno contra Atlas.
Los permisos específicos por rol siguen pendientes; hoy ambos acceden a la
pantalla autenticada. El usuario autorizó publicar esta implementación y hacer merge a develop cuando
la CI esté en verde; la autorización es puntual para esta entrega.

## Nombre del adaptador MongoDb

La carpeta contenedora se llama Repository, con R mayúscula, por indicación
actual del usuario. El adaptador, las clases, los namespaces y las claves de
configuración usan MongoDb. Configurar Persistence:Provider=MongoDb, Persistence:MongoDb y
ConnectionStrings:MongoDb. La configuración local ignorada también fue migrada
sin cambiar la conexión, la base ni los usuarios. El usuario pidió commit y PR
para este renombrado, sin autorizar el merge de esta entrega.

## Mensajería: 15/12/2026

Integración local con CloudAMQP mediante RabbitMQ.Client 7.3.1 (AMQP 0-9-1).
Puertos IMessagePublisher/IMessageInbox y caso de uso PublishDemoMessage en
Application; adaptadores, conexión y consumidor en Infrastructure/Messaging.
Activar Messaging:Enabled y ConnectionStrings:RabbitMq; la conexión real vive
solo en appsettings.Development.json ignorado. Fuera de localhost exigir AMQPS.
La configuración versionada desactiva mensajería por defecto.
Link 2 publica y muestra los mensajes consumidos del usuario actual. Endpoints
/api/messages/ (POST, sesión y CSRF) y /api/messages/received (GET, sesión).
Remitente tomado del usuario autenticado, nunca del cuerpo. Cola durable,
publicaciones persistentes con confirmación, ack manual y cola .failed para
mensajes inválidos o que fallan después de un reintento. El consumidor reintenta
la conexión sin bloquear la API ni registrar la URI privada.
Bandeja de demo: últimos 100 mensajes en memoria, deduplicación por ID mientras
permanezcan allí, por usuario. Se vacía al reiniciar; no equivale a procesamiento
exactamente una vez ni a historial persistente. Diseñada para una instancia local.
Pruebas: 37 unitarias, 8 integraciones sin servicios y 1 integración real con
CloudAMQP aprobadas. Las 6 integraciones Mongo requieren servidor local/CI.
La prueba Rabbit usa FIRSTNET_TEST_RABBITMQ y colas temporales firstnet_tests_GUID;
solo elimina esas colas. CI configurada con RabbitMQ temporal y MongoDB, sin claves
cloud. Compilación frontend y recorrido real en navegador verificados. Actualizar
BITACORA.md en formato breve. El usuario pidió publicar una PR con la demo y los ajustes de navegación.
No está autorizado el merge de esta entrega.

## Navegación: 15/12/2026

Nombre visible de la cátedra: Análisis de Sistemas 2k6, en login, cabecera y título
de la pestaña. Home es el acceso directo a la portada. Los demás enlaces viven en
el desplegable Menú, definido en frontend/src/Navigation.tsx. Para agregar opciones,
extender navigationItems. El desplegable cierra al elegir un enlace, pulsar Escape,
clic afuera o perder el foco; Escape devuelve el foco al botón. Mantener Home
fuera del desplegable. La navegación respeta las URLs hash y atrás/adelante.
