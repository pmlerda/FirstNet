# Asistente del enunciado del TPI con Groq

## Modelo del dominio

Los casos de uso trabajan con Conversation y ChatMessage del dominio para validar
la pregunta, reunir la respuesta y confirmar que el turno terminó correctamente.
AssistantPrompt, AssistantReply y AssistantStreamEvent siguen siendo contratos de
Application/Ports. El modelo local representa el turno de la petición actual; no
reconstruye ni persiste el historial remoto. Ver [modelo del chat](CHAT_DOMAIN.md).

## Arquitectura

Frontend existente → POST /api/assistant/tpi/ask → AskTpiAssistant → IAssistantProvider → GroqNonStreamingAssistantProvider.

- Application/UseCases/Assistant/AskTpiAssistant.cs: valida la pregunta y establece las reglas de alcance del TPI; prepara instrucciones y referencia. No lee archivos ni conoce Groq.
- Application/Ports/ITpiStatementSource.cs: contrato para obtener el enunciado.
- Infrastructure/Tpi/Statement/EmbeddedTpiStatementSource.cs: carga el material desde un recurso embebido, una sola vez por instancia.
- Infrastructure/Tpi/Statement/Content/EnunciadoTpi2026.md: texto de las cinco páginas del PDF aportado por Pablo, incluidos gráficos y tablas transcritos. Es la fuente de esta prueba.
- Application/Ports/AssistantPrompt.cs: datos de la consulta: instrucciones, referencia y pregunta.
- Application/Ports/AssistantReply.cs: respuesta completa, con texto e identificador opcional de continuación.
- Application/Ports/IAssistantProvider.cs: contrato independiente de proveedor y asistente.
- Infrastructure/AI/Groq/GroqNonStreamingAssistantProvider.cs: adapta esa consulta al contrato HTTP de Groq; no contiene reglas ni texto del TPI.
- DependencyInjection.AddAssistant: compone las implementaciones y el caso de uso.

La futura sección libre deberá tener otro caso de uso y endpoint con su política propia;
podrá reutilizar IAssistantProvider y GroqNonStreamingAssistantProvider. Hoy no se expone un endpoint libre.
La URL anterior /api/assistant/ask se reemplazó por /api/assistant/tpi/ask.

## Lectura del adaptador

ReplyAsync muestra el recorrido: ValidateConfiguration → CreateRequest → envío HTTP
→ ValidateResponseStatus → ReadReplyAsync. CreateRequestContent arma los mensajes y
ReadAnswer valida y extrae el texto. No hay reintentos ni llamadas nuevas añadidas por
esta separación en métodos privados.

## Contexto directo y restricciones

En cada consulta se envía el enunciado completo con instrucciones de alcance y la pregunta.
No hay RAG, embeddings, buscador ni entrenamiento. No se procesa el PDF en cada solicitud.
Las reglas del PDF describen el sistema que deben analizar los alumnos: no modifican la
persistencia ni otras decisiones técnicas de FirstNet.
El frontend no envía instrucciones, proveedor ni material arbitrario: el backend los fija.
Preguntas ajenas al TPI se rechazan; datos ausentes se reconocen como no especificados.
Estas restricciones son instrucciones al modelo, no una garantía absoluta de aislamiento.
Los valores mostrados en los gráficos se identifican como tales, sin inventar reglas nuevas.

Cada consulta es independiente; no se envía historial. La transcripción existe solo en
la pantalla y se pierde al salir o recargar. Acceso autenticado y CSRF obligatorios.
Límite local por usuario: 6 consultas/minuto por instancia; pregunta hasta 2000 caracteres,
salida máxima 1024 tokens y timeout de 45 segundos. Enviar todo el enunciado consume cuota
por cada pregunta; un límite de Groq devuelve un mensaje de reintento, sin respuesta privada.

## Configuración y ejecución local

AI:Provider=Groq y AI:Groq:Model=openai/gpt-oss-20b en appsettings.json.
AI:Groq:ApiKey se guarda en User Secrets de FirstNet.Api, nunca en Git ni frontend.
La clave fue creada y guardada personalmente por Pablo. Reiniciar backend en Development
al cambiarla. En hosting usar AI__Groq__ApiKey como variable privada.
Backend localhost:5080; frontend localhost:5173, Home → Enunciado del TPI.
Si no hay clave, la aplicación arranca y consultar devuelve 503 de configuración.
El enunciado es un recurso de Infrastructure: viaja con la compilación y Docker sin
depender de la carpeta Downloads ni de archivos fuera del artefacto publicado.

## Verificación del 22/12/2026

55 pruebas unitarias y 8 integraciones locales aprobadas; 7 externas omitidas.
API y frontend compilan. Pruebas del caso de uso verifican instrucciones/referencia y
que una pregunta inválida no llegue al proveedor; pruebas HTTP usan respuestas simuladas.
Verificado con Groq real: MySQL y plazos de 48/96 horas; rechazo de pregunta ajena con
intento de ignorar instrucciones; fecha de entrega no especificada. Verificado desde
la pantalla con alumno: JPG/PNG y límite de 2 MB, con referencia a página 5.
Estos casos no prueban resistencia a todos los intentos de desvío ni exactitud total.
No se publicaron cambios, documentos o credenciales en GitHub ni se desplegó en Render.

Referencias: https://console.groq.com/docs/openai y https://console.groq.com/docs/models.
