import { post } from './api'
import { readCourseChatEvents } from './courseChatStream'
import type { CourseChatEvent } from './courseChatStream'

export async function* streamCourseChat(question: string, conversationToken: string | null,
  signal: AbortSignal): AsyncGenerator<CourseChatEvent> {
  const response = await post('/assistant/course/stream', { question, conversationToken }, signal)
  if (!response.body || !response.headers.get('Content-Type')?.startsWith('text/event-stream'))
    throw new Error('No se pudo iniciar la respuesta del asistente.')
  yield* readCourseChatEvents(response.body, signal)
}
