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

El sitio muestra Análisis de Sistemas 2k6 en login, cabecera y pestaña, y Trabajo
práctico integrador 2k6 en ambos pies. Home es el botón del desplegable con ícono
de hamburguesa y fondo claro permanente. Contiene Inicio (portada), Link 2, Link 3
y Cerrar sesión. El saludo Hola, usuario queda fuera del menú, al extremo derecho.
Inicio presenta el desafío anual del TPI: casos de uso, plantillas, prototipos y
diagramas de clases, y aporte colaborativo de funcionalidades en la entrega final.
El proyecto concreto todavía se definirá. Guía para contribuir con IA es un botón
deshabilitado con la indicación Próximamente hasta elaborar el instructivo. El
usuario pidió quitar el botón Ver el proyecto en GitHub y la nota de acceso.
Link 2 contiene la demo RabbitMQ; Link 3 sigue como sección de ejemplo.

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
sin cambiar la conexión, la base ni los usuarios. El renombrado fue publicado y fusionado en la PR #6 con CI verde por
autorización expresa del usuario.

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
BITACORA.md en formato breve. La demo y los ajustes de navegación se entregan en la PR #7, cuyo merge fue
autorizado expresamente con la condición de CI verde.

## Navegación: 15/12/2026

El desplegable está en frontend/src/Navigation.tsx. Para agregar opciones, extender
navigationItems y el contenido de App. Home abre el menú y la opción Inicio vuelve
a la portada. El menú cierra al elegir un enlace, pulsar Escape, clic afuera o
perder el foco; Escape devuelve el foco al botón. La navegación usa URLs hash y
respeta atrás/adelante. El saludo permanece al extremo derecho de la cabecera.

## Entrega PR #7

El usuario terminó de pasar ajustes y autorizó subirlos a la PR #7 y hacer merge
a develop únicamente si la CI queda en verde. Esta autorización es puntual para
esta entrega y reemplaza la espera anterior mientras se ajustaba la pantalla.
Mantener la regla general de no crear merges futuros sin autorización explícita.
La bitácora refleja Done con fecha 15/12/2026 para las tareas realmente verificadas;
la guía con IA, los permisos por rol, los secretos y el despliegue siguen pendientes.
