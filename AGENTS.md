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
Usar hashes con sal. Solo InMemoryUserRepository crea automáticamente admin y alumno.
MongoDB y SQLite nunca crean ni modifican cuentas durante la inicialización.

## Git y entrega

GitHub: pmlerda/FirstNet. develop es la rama predeterminada; main contiene versiones
estables. Git Flow completo: feature/* desde develop y PR a develop;
release/X.Y.Z desde develop y PRs a main y develop; hotfix/X.Y.Z desde main y PRs
a main y develop, o a una release activa. Conservar merge commits. No hacer pushes
directos a develop/main. Ver CONTRIBUTING.md para el procedimiento de versiones.
GitHub no exige aprobaciones de revisión para fusionar: Pablo pidió cero aprobaciones
para poder fusionar sus propias PR. Esto no autoriza al asistente a fusionar por
iniciativa propia: esperar autorización explícita de Pablo en el chat y CI verde.
No habilitar auto-merge.

Desde el 17/12/2026 el repositorio es público por autorización explícita de Pablo.
El ruleset activo 29804029, Proteccion develop y main, aplica a refs/heads/develop
y refs/heads/main, sin bypass (también obliga al administrador). Exige PR y los checks
Backend - compilacion y tests, Frontend - TypeScript y compilacion y Git Flow - recorrido
de PR, todos de GitHub Actions, con rama actualizada antes de fusionar. Bloquea borrado
y force push. Aprobaciones requeridas: 0, sin Code Owners ni aprobación del último push.
Solo permite merge commits. Auto-merge sigue deshabilitado; develop es default.
La CI valida recorridos, backend, tests y frontend. La publicación de versiones
verifica el merge y etiqueta vX.Y.Z; no despliega la web.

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
adaptador MongoDb (MongoDB.Driver) y usa las cuentas existentes de FirstNet/Users.
La inicialización local del esquema está desactivada. Desde el 17/12/2026 las
conexiones de Atlas y CloudAMQP viven en .NET User Secrets para FirstNet.Api,
fuera del repositorio; se quitaron del archivo local ignorado. El proyecto API
incluye UserSecretsId y WebApplication.CreateBuilder carga los secretos en Development.
La rotación de las credenciales compartidas sigue pendiente por decisión del usuario.
Conectividad real con Atlas verificada: el backend arrancó en Development,
la inicialización finalizó y health, login admin/admin y consulta de sesión
respondieron HTTP 200. API local: http://localhost:5080.

## Pantalla autenticada

El sitio muestra Análisis de Sistemas 2k6 en login, cabecera y pestaña, y Trabajo
práctico integrador 2k6 en ambos pies. Home es el botón del desplegable con ícono
de hamburguesa y fondo claro permanente. Contiene Nuestro propósito (portada), Mensajes, Asistente de la cátedra
y Cerrar sesión. El saludo Hola, usuario queda fuera del menú, al extremo derecho.
Inicio presenta el desafío anual del TPI: casos de uso, plantillas, prototipos y
diagramas de clases, y aporte colaborativo de funcionalidades en la entrega final.
El proyecto concreto todavía se definirá. Guía para contribuir con IA es un enlace de texto sin destino activo,
con la etiqueta Próximamente al lado, hasta elaborar el instructivo. El
usuario pidió quitar el botón Ver el proyecto en GitHub y la nota de acceso.
Mensajes contiene la versión simple con historial en memoria y difusión a los
demás usuarios; Asistente de la cátedra tiene solo la interfaz de chat.

## Bitácora de trabajo

Mantener BITACORA.md como lista breve con dos secciones: Pendientes y Done.
Agrupar Pendientes con subtítulos: Repositorio y GitHub, Funcionalidades de la
aplicación, Infraestructura y despliegue, e Inteligencia artificial.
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
usa rol Alumno y contraseña de demostración indicada en README. Se crea automáticamente solo en memoria. Las cuentas previamente creadas en
SQLite y MongoDB se conservan; la inicialización ya no crea ni modifica usuarios. Se comprobaron login, sesión y logout de admin y alumno contra Atlas.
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
Puertos IMessagePublisher/IMessageRepository y caso de uso PublishMessage en
Application; adaptadores, conexión y consumidor en Infrastructure/Messaging.
Activar Messaging:Enabled y ConnectionStrings:RabbitMq; la conexión real vive
en User Secrets, no en appsettings.Development.json. Fuera de localhost exigir AMQPS.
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

## Pendientes para el 16/12/2026

El usuario pidió solo registrar para mañana: Link 2 se llamará Enviar mensajes;
los mensajes se entregarán a los demás usuarios mediante RabbitMQ internamente.
Agregar una campanita en la cabecera derecha, antes del saludo, que avise y permita
consultar los mensajes recibidos. No mostrar RabbitMQ ni detalles del broker en
las pantallas o mensajes visibles al usuario. Mantener los nombres técnicos que
sean necesarios en la implementación y documentación interna. El envío a los demás usuarios ya se implementó en la versión simple en memoria;
la campanita sigue pendiente. No publicar
ni fusionar estos pendientes sin una nueva instrucción del usuario.

## Objetivo de formación en arquitectura de IA

Pablo quiere usar esta aplicación como laboratorio para capacitarse en arquitectura
de software de IA. Su objetivo es realizar pruebas de concepto de los conceptos
principales en un horizonte de 2 a 3 semanas y preparar una postulación a un puesto
de arquitecto de IA. Es un pendiente principal de Inteligencia artificial en la
bitácora. Mañana ampliará el contexto para definir alcance, experiencia previa y
tiempo disponible. Por ahora registrar el objetivo; no contratar servicios ni
iniciar implementaciones o un cronograma sin definir el alcance con él.

## Punto de partida para la formación en IA

Pablo es ingeniero de software y tiene conocimientos de desarrollo y arquitectura.
Usa IA diariamente y trabaja con prompts, skills y otras herramientas. La formación
no debe tratarlo como principiante en software. Quiere organizar lo que conoce en
un marco conceptual y pasar de usuario de IA a diseñador y constructor de soluciones
que otras personas puedan utilizar. Enfocar el laboratorio en integrar modelos,
datos y herramientas, diseñar servicios y evaluar calidad, seguridad, operación y
costos; justificar decisiones y límites. El horizonte de 2 a 3 semanas corresponde
a pruebas de concepto y preparación de una postulación, no a una garantía laboral.
El detalle del plan se definirá en la próxima conversación con su disponibilidad.

## Nombres de secciones: 16/12/2026

El usuario aprobó estos nombres en Home: Nuestro propósito (antes Inicio, página
inicial), Mensajes (antes Link 2) y Asistente de la cátedra (antes Link 3). Mantener
el saludo al extremo derecho y Cerrar sesión dentro del desplegable. Se conservan
las rutas hash para no romper enlaces existentes. Mensajes conserva la demo actual;
el envío a otros usuarios y la campanita siguen pendientes. El asistente muestra
Próximamente, con interfaz de chat y sin integración de modelo. Esta tarea no autoriza PR
ni merge: conservar los cambios locales hasta recibir una instrucción de entrega.

La Guía para contribuir con IA se presenta como enlace de texto, no como botón.
Mantener Próximamente y aria-disabled hasta que exista el instructivo; no inventar
un destino de enlace. El usuario continúa pasando ajustes; mantenerlos locales.

## Presentación de Mensajes: 16/12/2026

La página Mensajes solo debe usar textos de la funcionalidad. Quitar Nuestro
espacio de aprendizaje de esa sección, Aprender con mensajes y toda explicación
sobre RabbitMQ, consumidores, memoria o instancias. Introducción: Publicar mensaje
a todos los usuarios. Confirmación de envío: Mensaje publicado. La versión simple posterior ya entrega los mensajes a otros usuarios; la campanita
sigue pendiente.
Conservar la implementación interna y no publicar ajustes hasta que lo pida Pablo.

## Mensajes simples para todos: 16/12/2026

El usuario eligió una primera versión sencilla: todos los usuarios pueden enviar
al resto, sin limitar por rol, y el remitente no recibe su propio mensaje. No
persistir mensajes en MongoDB, SQLite ni otra base. Mantener el broker existente.
El consumidor agrega una sola copia a InMemoryMessageRepository; ReadSentFor muestra
los propios y ReadReceivedFor los de todos los demás usuarios. La identidad se
toma de la sesión. Hay hasta 100 mensajes globales, deduplicados por ID mientras
estén retenidos. Los usuarios pueden consultar esos mensajes mientras la instancia
siga activa; al reiniciar o al superar el límite se pierde ese historial. Es una
única instancia de demostración, sin registro de entrega individual persistente.
GET /api/messages/sent y /received requieren sesión. La pantalla Mensajes tiene
formulario arriba y dos columnas de Enviados/Recibidos debajo; en móvil se apilan.
Actualiza cada 3 segundos y muestra el remitente en los recibidos. La autenticación
con su storage existente no cambia. La campanita es un pendiente aparte.
Verificado con pruebas unitarias, integración real en colas temporales CloudAMQP
y dos sesiones independientes de admin/alumno. Los cambios quedan locales hasta
que el usuario pida PR/merge.

## Interfaz del asistente: 16/12/2026

El usuario pidió únicamente armar la página con formato de chat. AssistantPage.tsx
muestra una presentación estática, área de conversación, campo de consulta y botón
de envío deshabilitado, con Próximamente. No hay funciones de envío, conversaciones
simuladas, llamadas a modelos ni endpoints de IA. Está accesible desde Home →
Asistente de la cátedra. Mantener el trabajo de IA funcional como pendiente. Build
frontend y presentación en navegador verificados. Cambios locales sin PR/merge.

El enlace Guía para contribuir con IA lleva a su lado la etiqueta Próximamente,
con la misma clase visual assistant-status usada en la página del chat. No mostrar
la etiqueta debajo del enlace. Mantener estos ajustes locales.

El formulario de Mensajes comparte el estilo del compositor del chat de IA:
campo de texto y botón compacto de flecha (chat-input-row/chat-send), con nombre
accesible Enviar mensaje. Evitar el botón de envío grande. Mantener las dos
columnas de Enviados y Recibidos. Ajuste local, sin publicación autorizada.

## Entrega del 16/12/2026

El usuario autorizó crear y publicar una PR con todos los ajustes actuales y hacer
merge a develop cuando la CI pase. Esta instrucción reemplaza la espera anterior
para la entrega de hoy y es puntual; no autoriza merges futuros. GitHub no permite
aprobar una PR propia cuando el autor y revisor son la misma cuenta pmlerda.
Conservar la arquitectura, los mensajes en memoria y los pendientes de IA/campanita.

## Usuarios iniciales y modelo en memoria: 16/12/2026

DemoUser fue eliminada. InMemoryUserRepository prepara admin/admin y alumno/2k6
al construirse, sin configuración externa. Guarda InMemoryUser (sin sufijo Dto),
con ToDomain() y FromDomain(), igual que los modelos de los otros adaptadores.
Se retiró SeedDemoUser de la configuración y del código de ejecución. MongoDB
solo puede inicializar el índice y SQLite aplicar migraciones, por opción explícita
en Development; ninguno crea cuentas. La configuración local conserva las
conexiones existentes y desactiva InitializeDatabase. No hay autorización de PR
ni merge para esta refactorización.

## Repositorio de mensajes: 16/12/2026

El puerto se llama IMessageRepository y permanece en Application/Ports.
InMemoryMessageRepository vive en Infrastructure/Repository/InMemory junto al
repositorio de usuarios. Conserva el límite de 100 mensajes y los filtros de
enviados/recibidos. RabbitMQ permanece en Messaging; el registro está centralizado en DependencyInjection.

## Registro de infraestructura centralizado: 16/12/2026

Por preferencia de Pablo, todos los registros de Infrastructure se concentran en
DependencyInjection, separados en AddSecurity, AddRepositories, métodos para cada
proveedor y AddMessaging. Program llama solo a AddFirstNetInfrastructure para
registrar infraestructura. MessagingRegistration fue eliminada. La inicialización
del esquema sigue en InitializeFirstNetDatabaseAsync, separada del registro.
Mantener los cambios locales: el usuario indicó que por ahora no se arme la PR.

## Entrega de la refactorización de infraestructura: 16/12/2026

Pablo autorizó commit, publicación y merge de estos ajustes a develop, mediante
PR y con CI verde. Esta autorización reemplaza la espera anterior solo para esta
entrega: usuarios iniciales en memoria, repositorio de mensajes y registros
centralizados en DependencyInjection. No autoriza merges futuros.

## Casos de uso de Application: 16/12/2026

Organizar Application por funcionalidad con clases por acción: AuthenticateUser,
PublishMessage, GetSentMessages y GetReceivedMessages. Los endpoints llaman a los
casos de uso y no consultan directamente los repositorios. Las consultas en memoria
usan Execute síncrono y la publicación ExecuteAsync. Message pertenece a Domain;
Message es el único modelo de mensaje en Domain. MessagingUnavailableException
está en Application/Common/Exceptions. No usar nombres DemoMessage
ni PublishDemoMessage. Mantener el registro de mensajería y sus casos de uso dentro
de DependencyInjection. Cambios locales hasta una nueva autorización de entrega.

Las excepciones propias de Application se agrupan en Common/Exceptions;
MessagingUnavailableException usa el namespace FirstNet.Application.Common.Exceptions.
No crear un proyecto compartido adicional para este cambio.

Por decisión de Pablo se eliminó ReceivedMessage: usar solo Domain.Message para
publicar, almacenar y consultar. Enviados/recibidos se distinguen por remitente.
Se eliminó ReceivedAt. La API devuelve listas planas de Message y React usa sentAt
en ambas columnas. Application conserva casos de uso y Common/Exceptions.

Infrastructure/Messaging/Kafka existe junto a RabbitMq como carpeta reservada
por pedido de Pablo. Contiene solo .gitkeep: Kafka no está implementado ni registrado.

IAuthenticateUser es un puerto de entrada y se ubica en Application/Ports.
AuthenticateUser se ubica en UseCases/Authentication. Los modelos AuthenticationStatus,
AuthenticationResult y AuthenticatedUser se ubican en Common/Results, en archivos propios.

## Organización de Application por responsabilidad: 16/12/2026

UseCases/Authentication contiene AuthenticateUser; UseCases/Messaging contiene
PublishMessage, GetSentMessages y GetReceivedMessages. Ports contiene los contratos.
Common/Results contiene AuthenticationResult, AuthenticationStatus y AuthenticatedUser,
que son resultados de aplicación sin el hash de contraseña. Common/Exceptions contiene
las excepciones. Message y User son modelos de Domain. Los namespaces reflejan las
carpetas. Mantener cambios locales hasta nueva autorización de PR/merge.

## Publicador deshabilitado: 17/12/2026

DisabledMessagePublisher vive en Infrastructure/Messaging/Disabled/DisabledMessagePublisher.cs, implementa
IMessagePublisher y rechaza publicaciones con MessagingUnavailableException.
DependencyInjection solo lo registra cuando Messaging:Enabled=false; no debe
contener esta implementación como clase anidada. No simula envíos exitosos.

## Conexiones en User Secrets: 17/12/2026

Pablo acotó el trabajo a mover las conexiones, sin rotarlas todavía. Se guardaron
ConnectionStrings:MongoDb y ConnectionStrings:RabbitMq con dotnet user-secrets
mediante entrada estándar, sin imprimir valores ni incluirlos en argumentos.
Se verificó la copia antes de eliminarlas del appsettings.Development.json local.
La API reiniciada cargó los secretos en Development y conectó con Atlas y RabbitMQ.
Nunca usar user-secrets list en salidas visibles: muestra las credenciales.
User Secrets es almacenamiento local de desarrollo, no una bóveda de producción.

## Entrega de organización de Application y secretos: 17/12/2026

Pablo autorizó commit, publicación de PR y merge a develop con CI verde para
los cambios pendientes: UseCases/Ports/Common, Message único, adaptadores de
mensajería Disabled/Kafka, User Secrets y actualización de bitácora. La autorización
reemplaza la espera local para esta entrega; no habilita merges futuros.

## Repositorio público y ramas protegidas: 17/12/2026

Pablo confirmó expresamente hacer público pmlerda/FirstNet. Se revisaron 217 blobs
del historial local sin hallar las credenciales cloud conocidas ni patrones de claves
privadas. GitHub solicitó reautenticación y el usuario la completó personalmente.
Se creó y verificó el ruleset activo 29804029. Develop y main reportan protected=true.
Las notas históricas sobre GitHub Free privado y aprobaciones obligatorias fueron
superadas por esta decisión: PR y CI obligatorias, cero aprobaciones y sin bypass.
No añadir reglas de aprobación ni CODEOWNERS obligatorio sin nueva instrucción.

## Entrega de documentación de reglas: 17/12/2026

Pablo autorizó commit, publicación de PR y merge a develop con CI verde para
BITACORA.md, CONTRIBUTING.md y esta memoria sobre el repositorio público, el
ruleset activo y cero aprobaciones. La autorización es puntual para esta entrega.

## Preparación de Render: 18/12/2026

Pablo eligió Render Free y autorizó comenzar la preparación del plan de despliegue
desde releases. Docker compila React + .NET en un servicio; render.yaml usa main
y autoDeployTrigger off. VERSION debe coincidir con release/hotfix. release.yml
encadena deploy después de publicar usando ref=SHA y verifica /api/version + health.
El deploy se habilita con vars.RENDER_SERVICE_URL y secrets.RENDER_DEPLOY_HOOK_URL.
Sin la variable se omite para permitir configurar la primera release. No hay
servicio ni despliegue cloud verificados todavía; faltan cuenta/conexión y primer
release. No marcar despliegue como Done hasta comprobarlo realmente.
La API sirve wwwroot; reconoce PORT y AllowedHosts del hostname de Render. Solo
RENDER=true aplica el esquema HTTPS del ingreso TLS administrado de Render; no
acepta X-Forwarded-For del visitante ni habilita confianza global de proxies.
Prueba local Production con InMemory, React, Secure/CSRF y versión aprobada.
Docker no está instalado localmente: el build/arranque pasó en GitHub Actions.
La autorización y el estado actual de la release se detallan en la siguiente sección.
Guía operativa en docs/RENDER.md.

## Primera release preparada: 18/12/2026

Pablo tiene una cuenta independiente en Render (no usó GitHub para iniciar sesión).
El repositorio es público y puede conectarse a Render por URL sin vincular el login.
Autorizó fusionar PR #12 a develop y preparar release/1.0.0. PR #12 fue fusionada
con backend, frontend, Git Flow y Docker en verde; merge 1d4312dd1944518fb750fde96ac13978aa69ff06.
Release/1.0.0 nació de ese merge; VERSION=1.0.0. Se prepara su PR a main con esta
actualización documental. La publicación de v1.0.0 y la creación del servicio Render
siguen pendientes: no afirmar que exista una release ni un despliegue cloud.
No fusionar la PR a main sin autorización explícita. Tras publicarla, devolver
la misma release a develop; no borrar la rama antes de esa integración.

## Versión 1.0.0 publicada: 18/12/2026

Pablo autorizó fusionar PR #13, publicar v1.0.0 y continuar con Render. PR #13 se
fusionó a main en 326998920241ecc924115e5d9c6681a3c23b2367. Workflow de publicación
50270429570 aprobó sus verificaciones y creó la release no borrador v1.0.0 sobre
ese commit. PR #14 devolvió la misma release a develop con CI verde; merge
1a15ca9dfffe391eb69f2eadb2162127f4a26dce. No se borró la rama de release.
Cuenta de Render independiente de GitHub, iniciada por el usuario. Se preparó
un Web Service por Public Git Repository: pmlerda/FirstNet, name firstnet-2k6,
Docker, main, Virginia, Free $0, health /api/health, Auto-Deploy Off. Se cargaron
solo opciones no secretas; ConnectionStrings__MongoDb y ConnectionStrings__RabbitMq
tienen sus campos preparados sin valores. Aún no se creó el servicio. El usuario
debe completar las conexiones privadas desde User Secrets y ejecutar el primer
deploy. Luego comprobar servicio/versión, permitir salidas de Render en Atlas y
configurar el deploy hook en GitHub Actions sin exponer secretos.

## Servicio Render creado y verificación parcial: 18/12/2026

Pablo confirmó expresamente Deploy web service. Servicio firstnet-2k6 creado en
Render Free, Virginia, Docker, main, Auto-Deploy Off. ID srv-dciga48u01pc73cq7jog.
URL pública https://firstnet-2k6.onrender.com. Deploy inicial dep-dciga4ou01pc73cq7lfg
del SHA 326998920241ecc924115e5d9c6681a3c23b2367. React, /api/health y /api/version
(ver.1.0.0 + SHA exacto) respondieron correctamente.
El login devolvió HTTP500: MongoDB.Driver rechazaba la URI porque el usuario copió
desde JSON los escapes Unicode literales (\u002B y \u0026). Se corrigió únicamente
el formato del valor existente en Render, sin modificar usuario/contraseña; Save
and deploy creó dep-dcigd0flot8c73amusi0. Nuevo deploy Live y consumidor RabbitMQ
activo en logs. Nunca imprimir valores de conexión ni hook.
Atlas tiene activos los rangos 74.220.49.0/24 y 74.220.57.0/24 autorizados por Pablo.
Login, sesión, consulta de mensajes y logout de admin/alumno verificados por HTTPS.
RENDER_DEPLOY_HOOK_URL guardado como secreto y RENDER_SERVICE_URL como variable de
GitHub Actions. No imprimir sus valores privados.

## Ajustes y prueba completa de v1.0.1: 19/12/2026

Pablo autorizó realizar autónomamente feature, PR, merges con CI verde, release
v1.0.1 y despliegue automático en Render. Cambiar Ver por un ojo accesible y reunir
Nuestro espacio de aprendizaje · Trabajo práctico integrador 2K6 dentro del recuadro
verde. Verificado: PR #15 -> develop (1ba5c9841742d3386a5a9a229d9c4782a4455980),
PR #16 release/1.0.1 -> main (665efa63b9ce661e1d1a51e98ed186161df6c05b).
Workflow 50481532403 publicó v1.0.1 y desplegó automáticamente en Render; todos
sus jobs exitosos. /api/version devolvió 1.0.1 y SHA exacto. Comprobados desde
la web el ojo, su alternancia, login de alumno y encabezado unificado sin texto
fuera del recuadro. PR #17 devuelve la misma release a develop con estas notas.
