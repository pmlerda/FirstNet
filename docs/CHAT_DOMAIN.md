# Modelo de dominio del chat

Los dos casos de uso de asistentes trabajan con el mismo modelo de dominio.
La diferencia entre respuesta completa y streaming permanece en los puertos y
adaptadores de IA, sin duplicar las entidades por la forma de entrega.

| Tipo | Responsabilidad |
| --- | --- |
| Domain/Conversation | Identifica al propietario y al asistente (Tpi o Course); agrupa los mensajes y controla la secuencia de turnos. |
| Domain/ChatMessage | Representa una pregunta o una respuesta, su texto y si está completa. Valida la pregunta y el tamaño y contenido de la respuesta. |
| Application/Ports/AssistantPrompt | Consulta enviada al proveedor, con instrucciones, referencia y pregunta. |
| Application/Ports/AssistantReply | Respuesta completa del proveedor y referencia opcional de continuidad. |
| Application/Ports/AssistantStreamEvent | Fragmentos y confirmación de finalización que entrega el proveedor con streaming. |
| Application/Common/Results | Resultados que los casos de uso entregan a la API. |

## Recorrido sin streaming

AskTpiAssistant crea una Conversation del usuario para el asistente Tpi. AddQuestion
valida y normaliza la pregunta y abre una respuesta en curso. El caso de uso prepara
AssistantPrompt y consulta IAssistantProvider. Al recibir AssistantReply, incorpora
el texto y llama CompleteAnswer. Solo después protege la referencia remota, cuando
el proveedor soporta historial, y construye AssistantAnswer.

## Recorrido con streaming

AskCourseAssistant crea una Conversation para Course y agrega la pregunta. Cada
AssistantTextDelta se incorpora mediante AppendAnswer y se entrega inmediatamente
como CourseChatText. No se espera al final para mostrar los fragmentos. La respuesta
del dominio reúne el texto de forma incremental, con un máximo de 65536 caracteres.

AssistantStreamCompleted permite llamar CompleteAnswer y emitir CourseChatCompleted
con la referencia protegida. Una respuesta vacía, interrumpida, fallida o sin la
confirmación del proveedor nunca produce una referencia nueva. Detener o cancelar
conserva el comportamiento existente de la pantalla.

## Reglas y alcance

- La conversación requiere un usuario válido y un asistente definido por el caso de uso.
- Una pregunta tiene de 1 a 2000 caracteres antes de quitar espacios externos.
- Cada pregunta abre una respuesta; otra pregunta requiere completar la anterior.
- Una respuesta admite fragmentos mientras está en curso. Para completarla debe contener texto que no sea solo espacios.
- Una respuesta terminada no puede volver a modificarse.
- El dominio no conoce Gemini, Groq, HTTP, SSE, tokens protegidos ni identificadores remotos.

Los casos de uso crean el modelo durante cada petición. Solo contiene el turno
actual que conoce el backend; no se descargan ni reconstruyen los mensajes anteriores
del proveedor. No hay repositorio de conversaciones, almacenamiento nuevo ni un ID
local de conversación expuesto como si fuera una sesión persistente.

Gemini continúa utilizando previous_interaction_id y su historial remoto; Groq
mantiene las consultas independientes. El frontend conserva la transcripción visible
y la referencia protegida como antes. El objeto de dominio de la petición se descarta
cuando esta finaliza. Las reglas de secuencia permiten trabajar con varios turnos
en una misma instancia si en el futuro se define cómo recuperarla y almacenarla.

Las pruebas del dominio cubren secuencia, validación, estado parcial, cierre y
aislamiento entre instancias. Las pruebas de casos de uso verifican que una salida
inválida no confirme historial. Las integraciones existentes comprueban la entrega
progresiva, cancelación y separación entre cuentas y secciones.
