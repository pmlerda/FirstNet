# Asistente del TPI con Gemini e historial del proveedor

## Modelo del dominio

Los casos de uso trabajan con Conversation y ChatMessage del dominio para validar
la pregunta, reunir la respuesta y confirmar que el turno terminó correctamente.
AssistantPrompt, AssistantReply y AssistantStreamEvent siguen siendo contratos de
Application/Ports. El modelo local representa el turno de la petición actual; no
reconstruye ni persiste el historial remoto. Ver [modelo del chat](CHAT_DOMAIN.md).

## Flujo y arquitectura

El frontend conserva la transcripción visible y una referencia opaca mientras está
abierta la sección. POST /api/assistant/tpi/ask obtiene el usuario desde la cookie,
valida CSRF y llama a AskTpiAssistant. No acepta un usuario ni un identificador de
Google arbitrarios desde el cliente.

AskTpiAssistant conserva las reglas del enunciado y usa IAssistantProvider e
IAssistantConversationTokens. No conoce HTTP, Gemini ni Data Protection.
AssistantPrompt (entrada) y AssistantReply (respuesta completa) pertenecen a
Application/Ports; AssistantAnswer es un resultado de Application. El recorrido con
streaming usa AssistantStreamEvent, también en Ports, para entregar fragmentos y
confirmar el final. Estos tipos describen el contrato con el proveedor, no el dominio. La dependencia se compone en DependencyInjection mediante
AddAssistant, AddGroqAssistant y AddGeminiAssistant.

Infrastructure/AI/Gemini/GeminiNonStreamingAssistantProvider usa la Interactions API v1 de Google:

1. Primera pregunta: envía el enunciado completo, la pregunta y las instrucciones.
2. Google devuelve la respuesta y el identificador de la interacción almacenada.
3. La referencia vuelve al navegador protegida mediante ASP.NET Core Data Protection,
   vinculada a la cuenta autenticada, sección, proveedor y modelo, con vigencia de 23 horas.
4. Siguiente pregunta: el backend valida esa referencia y envía solo la nueva pregunta,
   previous_interaction_id y las instrucciones. Google recupera el historial.

El backend mantiene el turno actual en objetos de dominio durante la petición,
sin persistir los mensajes ni crear una colección de conversaciones.
Las reglas deben enviarse en todos los turnos porque Google no las hereda. Los mensajes
previos sirven para interpretar preguntas, no para agregar requisitos al enunciado.
El texto de respuesta se renderiza como texto seguro. No se muestran pensamientos
internos, cuerpos de error del proveedor ni claves. Debajo de cada respuesta se muestra
el nombre del proveedor y, con Gemini, los primeros 20 caracteres de su Interaction ID
seguidos de puntos suspensivos, al lado del nombre y sin etiqueta. El ID completo
puede verse al pasar el puntero. Ese ID cambia por turno: no
es un identificador fijo de sesión. Se muestra como información, pero el backend solo
acepta la referencia protegida para continuar, nunca un ID remoto arbitrario.

## Lectura del adaptador sin streaming

ReplyAsync muestra el recorrido: ValidateConfiguration → CreateRequest → envío HTTP
→ ValidateResponseStatus → ReadReplyAsync. CreateRequestBody prepara los datos de
Gemini y ReadAnswer extrae solo el texto final. Los errores se traducen a excepciones
públicas, sin exponer cuerpos del proveedor. GeminiStreamingAssistantProvider mantiene
su recorrido separado para poder comparar ambas implementaciones.

## Configuración local y costos

El repositorio mantiene AI:Provider=Groq. AI:Gemini:Enabled=false bloquea cualquier
solicitud a Gemini, aun si hay una clave. El modelo preparado es gemini-3.5-flash-lite.
Para usarlo en Development, guardar en User Secrets de FirstNet.Api:

- AI:Provider = Gemini
- AI:Gemini:Enabled = true
- AI:Gemini:ApiKey = la clave privada del proyecto
- AI:Gemini:Model = gemini-3.5-flash-lite (opcional: ya es el valor predeterminado)

En hosting las claves equivalentes usan doble guion bajo: AI__Provider,
AI__Gemini__Enabled, AI__Gemini__ApiKey y AI__Gemini__Model.
No poner la clave en appsettings, frontend, documentación ni comandos que la expongan.
Reiniciar la API después de cambiar User Secrets.

Antes de habilitar llamadas, comprobar en Google AI Studio que el proyecto de esa
clave sea Free Tier y que no tenga una cuenta de facturación asociada. No configurar
facturación, créditos ni recargas para este laboratorio. Enabled es un bloqueo local:
no consulta el nivel de Google y no constituye un límite monetario. Si alguien cambia
el proyecto al nivel pago, esas solicitudes podrían generar costos.

Usar solo un modelo disponible en Free Tier y respetar sus cuotas. No hay reintentos
automáticos ni sustitución por un proveedor o modelo pago. El límite de salida es
1024 tokens; el timeout es 45 segundos; la API conserva su límite de 6 consultas por
minuto por usuario e instancia. El contexto anterior también consume cuota al seguir
una conversación, aunque no viaje nuevamente desde nuestra aplicación.

## Alcance y límites

Google documenta retención de un día en Free Tier. No es un archivo permanente de
conversaciones. La referencia local vence antes; un error al continuar exige elegir
Nueva conversación, sin reintentar automáticamente ni ocultar el reinicio.

Nueva conversación descarta la referencia y la transcripción local; no borra lo que
Google conserva hasta su vencimiento. Salir de la sección, recargar, cerrar sesión o
reiniciar la API también impide continuar desde esta pantalla. No hay recuperación
entre visitas ni listado de conversaciones anteriores. Las claves de Data Protection
son efímeras en esta demostración. Dos personas que comparten la misma cuenta no son
identidades distintas: el aislamiento se hace por cuenta y referencia del chat.

Groq sigue disponible, con preguntas independientes y sin referencias de historial.
OpenAI permanece reservado; no se activó su API ni facturación. No hay RAG,
entrenamiento, resolución docente ni herramientas adicionales del modelo.

En Free Tier, Google puede utilizar entradas y respuestas para mejorar sus productos.
Usar el enunciado de prueba y evitar datos personales de alumnos o entregas privadas.
Las restricciones por instrucciones no garantizan que el modelo nunca se desvíe.

## Verificación

Las pruebas HTTP usan respuestas simuladas y no consumen servicios externos. Cubren
bloqueo sin habilitación o clave, primer turno, continuación sin reenviar material,
instrucciones en ambos turnos, errores/cuotas, respuesta incompleta y cancelación.
También se prueban referencias vencidas y rechazo entre cuentas, modelos o servidores.

La prueba real local del 23/12/2026 confirmó dos turnos por API y dos desde el chat:
primero se asignó un nombre a unas fotos del reclamo y se preguntaron los formatos;
luego se consultó su tamaño usando ese nombre. Respondió JPG/PNG y 2 MB, respectivamente.
Se verificaron Enter y Nueva conversación en la interfaz. No se publicó ni desplegó.

Referencias oficiales: [Interactions y retención](https://aistudio.google.com/docs/interactions-overview),
[configuración de Free Tier](https://aistudio.google.com/docs/billing) y
[modelo y tarifas](https://aistudio.google.com/docs/models/gemini-3.5-flash-lite).
