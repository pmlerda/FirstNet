# Chat de la cátedra: recorrido nuevo con streaming

## Modelo del dominio

Los casos de uso trabajan con Conversation y ChatMessage del dominio para validar
la pregunta, reunir la respuesta y confirmar que el turno terminó correctamente.
AssistantPrompt, AssistantReply y AssistantStreamEvent siguen siendo contratos de
Application/Ports. El modelo local representa el turno de la petición actual; no
reconstruye ni persiste el historial remoto. Ver [modelo del chat](CHAT_DOMAIN.md).

## Qué ofrece

Home → Chat de la cátedra, o http://localhost:5173/#link-4 en desarrollo.
Permite consultas generales de Análisis de Sistemas y orientación sobre el TPI.
Para requisitos concretos del TPI utiliza el enunciado embebido; no conoce otros
materiales, fechas de cursada ni criterios docentes que no se hayan proporcionado.
No hay RAG ni entrenamiento. Las restricciones son instrucciones al modelo, no una
garantía de exactitud o de aislamiento frente a cualquier intento de desvío.

La sección Enunciado del TPI conserva su recorrido de respuesta completa.
Chat de la cátedra tiene un recorrido separado que permite comparar ambos enfoques.
No se transmite audio ni se abre una sesión Realtime: una petición HTTP recibe
texto progresivamente mediante Server-Sent Events (SSE).

## Archivos para seguir el recorrido

| Capa | Archivo | Responsabilidad |
| --- | --- | --- |
| Frontend | frontend/src/CourseChatPage.tsx | Envía la pregunta, agrega los fragmentos a la respuesta y permite detenerla. |
| Frontend | frontend/src/courseChatApi.ts | Hace POST con sesión, CSRF y cancelación; solicita un flujo. |
| Frontend | frontend/src/courseChatStream.ts | Decodifica UTF-8 y reconstruye eventos aunque un paquete contenga medio evento o varios. |
| API | backend/src/FirstNet.Api/Endpoints/CourseChatEndpoints.cs | Valida la sesión y CSRF; transmite cada evento y vacía el buffer de salida. |
| Application | backend/src/FirstNet.Application/UseCases/Assistant/AskCourseAssistant.cs | Valida la consulta, define las instrucciones generales y entrega fragmentos. |
| Puerto | backend/src/FirstNet.Application/Ports/IStreamingAssistantProvider.cs | Contrato nuevo: una secuencia asíncrona de eventos, independiente de HTTP y Gemini. |
| Contrato del puerto | backend/src/FirstNet.Application/Ports/AssistantStreamEvent.cs | Distingue un fragmento de texto de la confirmación de finalización. |
| Infrastructure | backend/src/FirstNet.Infrastructure/AI/Gemini/GeminiStreamingAssistantProvider.cs | Activa streaming en Gemini y traduce sus eventos al contrato interno. |
| Composición | backend/src/FirstNet.Infrastructure/DependencyInjection.cs | AddCourseChat registra el adaptador y compone el caso de uso. |

El frontend llama a POST /api/assistant/course/stream. La API autentica al usuario
mediante la cookie y toma su identificador de sus claims. El frontend no elige el
usuario, las instrucciones, el modelo ni el material de referencia.

El caso de uso recibe IStreamingAssistantProvider y utiliza IAsyncEnumerable para
entregar eventos mientras llegan. No espera a construir una cadena con la respuesta
completa. El adaptador usa ResponseHeadersRead y el SseParser de .NET para interpretar
la respuesta de Google. Solo envía texto de pasos model_output; descarta pensamientos
y eventos internos. No hay animación ni demoras artificiales para simular streaming.

La API llama FlushAsync después de cada evento. El navegador utiliza fetch con POST
y lee Response.body mediante un ReadableStream. EventSource no se usa, ya que esta
solicitud necesita cuerpo JSON, cookie de sesión y cabecera CSRF.

## Lectura del adaptador con streaming

ReplyStreamAsync entrega eventos y traduce errores al avanzar el flujo.
SendAndReadEventsAsync muestra el recorrido: validar configuración, crear timeout y
solicitud, enviar por HTTP, validar respuesta y leer eventos. ReadEventsAsync interpreta
cada frame SSE y ReadEvent decide qué hacer: RegisterOutputStep, ReadTextDelta o
ReadCompletion. StreamState conserva solo el estado de esa respuesta, sin compartirlo
entre solicitudes.

AssistantReply contiene una respuesta completa. AssistantStreamEvent representa cada
entrega progresiva: AssistantTextDelta contiene texto y AssistantStreamCompleted
confirma el final con su referencia de continuación. Los tres contratos, junto con
AssistantPrompt, están en Application/Ports; no conocen HTTP, SSE ni Gemini.

## Contrato entre nuestra API y React

- delta: contiene text, que se agrega a la respuesta visible.
- completed: confirma el final e incluye provider, interactionId y conversationToken.
- error: contiene un mensaje público de error; no es una confirmación de éxito.

Cada evento tiene este formato; el JSON conserva los saltos de línea escapados:

```text
event: delta
data: {"text":"Un actor "}

```

Los eventos de Google se interpretan solamente en el adaptador; sus formatos y
cuerpos de error no se exponen directamente al navegador. Nuestra API define su
propio contrato sencillo de eventos.

Antes del primer fragmento se pueden devolver errores HTTP normales, como 400,
401, 409 o 503. Después de iniciar la respuesta SSE ya no se puede cambiar su estado
HTTP: los errores se notifican mediante un evento error. EOF sin completed siempre
se considera una respuesta incompleta, tanto en backend como en frontend.

## Historial, identidad y cancelación

La primera petición a Gemini incluye material, instrucciones y pregunta. Las
siguientes incluyen la pregunta nueva, las instrucciones y previous_interaction_id.
Google mantiene el historial. El backend conserva en Conversation únicamente el
turno actual mientras procesa la petición, sin guardar un historial persistente.

Solo cuando Google confirma status=completed se protege el nuevo identificador y
se entrega al navegador. La protección se vincula a la cuenta, al modelo y a la
sección course-chat. Las referencias del chat anterior del TPI no se aceptan aquí,
ni se aceptan referencias de otra cuenta. La vigencia local es de 23 horas y las
claves del servidor son efímeras en esta demostración.

Detener usa AbortController. La cancelación se propaga de fetch a RequestAborted,
al caso de uso y a la lectura HTTP de Gemini. El texto que ya llegó se conserva como
respuesta detenida. El historial local conserva la referencia de la última respuesta
completa, sin incorporar una respuesta parcial. Salir de la sección también aborta
la petición activa. Nueva conversación descarta la transcripción y su referencia
local; no borra datos remotos ni recupera conversaciones de visitas anteriores.

## Configuración y límites

Este adaptador usa las opciones AI:Gemini existentes y la clave de User Secrets.
El chat nuevo usa Gemini aunque AI:Provider seleccione Groq para el chat anterior.
AI:Gemini:Enabled=false bloquea ambos adaptadores Gemini. No hay fallback a otro
proveedor, reintentos automáticos ni cambios de facturación.

Se conservan 2000 caracteres por pregunta, 1024 tokens de salida y la cuota local
compartida de 6 consultas/minuto por cuenta e instancia. El adaptador nuevo limita
a 45 segundos toda la operación, incluida la lectura del cuerpo; el timeout de
HttpClient con ResponseHeadersRead, por sí solo, no cubre esa lectura.

Usar el proyecto Gemini Free Tier ya configurado, sin habilitar facturación. La
bandera Enabled no comprueba el estado económico de Google ni limita cobros si se
cambia el proyecto a un plan pago. En el nivel gratuito Google puede usar entradas
y respuestas para mejorar sus productos: evitar datos personales de alumnos.

## Cómo verificarlo

Backend: dotnet test backend/FirstNet.slnx -c Release.
Frontend: npm test y npm run build dentro de frontend.
Las pruebas automatizadas usan HTTP y proveedores simulados, no claves cloud.

Se prueban fragmentos disponibles antes del final, errores después de texto parcial,
EOF incompleto, UTF-8 dividido entre paquetes, cancelación, CSRF, cuentas distintas y
referencias de otra sección. Las pruebas de la API ejecutan el endpoint real con un
proveedor simulado mediante WebApplicationFactory.

La prueba local real del 28/12/2026 confirmó dos consultas encadenadas por API. En una
consulta, el primer fragmento llegó a 1,67 s y el final a 2,37 s; no es un benchmark
ni una garantía de latencia. En la interfaz se verificaron Enter, respuesta general
de la materia, Detener, Nueva conversación y el acceso por Home.

La respuesta visible y el identificador se renderizan como texto seguro. Los datos
no se interpretan como HTML. El proveedor y los primeros 20 caracteres del ID se
muestran juntos, cerca de la respuesta, como en el chat anterior.

Referencias: [streaming de Gemini](https://aistudio.google.com/docs/streaming),
[Interactions API v1](https://aistudio.google.com/api-reference/interactions-api/create-interaction?api-version=v1)
y [SseParser de .NET](https://learn.microsoft.com/dotnet/api/system.net.serversentevents.sseparser.create).
