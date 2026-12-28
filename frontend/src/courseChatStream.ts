export type CourseChatEvent =
  | { type: 'delta'; text: string }
  | { type: 'completed'; provider: string; interactionId: string; conversationToken: string }

class CourseChatStreamError extends Error {}

// Un paquete de red puede contener medio evento o varios: los eventos se separan por una línea vacía.
export async function* readCourseChatEvents(body: ReadableStream<Uint8Array>, signal?: AbortSignal): AsyncGenerator<CourseChatEvent> {
  const reader = body.getReader()
  const decoder = new TextDecoder('utf-8', { fatal: true })
  let buffer = ''
  let hasText = false
  const abort = () => { void reader.cancel().catch(() => {}) }
  signal?.addEventListener('abort', abort, { once: true })
  try {
    while (true) {
      signal?.throwIfAborted()
      const { done, value } = await reader.read()
      signal?.throwIfAborted()
      buffer += done ? decoder.decode() : decoder.decode(value, { stream: true })
      if (buffer.length > 262144) throw new CourseChatStreamError('No se pudo leer la respuesta del asistente.')
      let separator: RegExpExecArray | null
      while ((separator = /\r\n\r\n|\n\n|\r\r/.exec(buffer))) {
        const frame = buffer.slice(0, separator.index)
        buffer = buffer.slice(separator.index + separator[0].length)
        let kind = 'message'
        const data: string[] = []
        for (const line of frame.split(/\r\n|\r|\n/)) {
          if (line.startsWith(':')) continue
          const colon = line.indexOf(':')
          const field = colon < 0 ? line : line.slice(0, colon)
          const raw = colon < 0 ? '' : line.slice(colon + 1)
          const content = raw.startsWith(' ') ? raw.slice(1) : raw
          if (field === 'event') kind = content
          if (field === 'data') data.push(content)
        }
        if (!data.length || !['delta', 'completed', 'error'].includes(kind)) continue
        let payload: Record<string, unknown>
        try { payload = JSON.parse(data.join('\n')) }
        catch { throw new CourseChatStreamError('No se pudo leer la respuesta del asistente.') }
        if (!payload || typeof payload !== 'object' || Array.isArray(payload))
          throw new CourseChatStreamError('No se pudo leer la respuesta del asistente.')
        if (kind === 'error') throw new CourseChatStreamError(typeof payload.message === 'string'
          ? payload.message : 'La respuesta quedó incompleta. Intentá nuevamente.')
        if (kind === 'delta') {
          if (typeof payload.text !== 'string') throw new CourseChatStreamError('No se pudo leer la respuesta del asistente.')
          hasText ||= payload.text.trim().length > 0
          yield { type: 'delta', text: payload.text }
        } else {
          if (!hasText || typeof payload.provider !== 'string' || !payload.provider ||
              typeof payload.interactionId !== 'string' || !payload.interactionId ||
              typeof payload.conversationToken !== 'string' || !payload.conversationToken)
            throw new CourseChatStreamError('No se pudo confirmar la respuesta completa. Intentá nuevamente.')
          yield { type: 'completed', provider: payload.provider, interactionId: payload.interactionId,
            conversationToken: payload.conversationToken }
          return
        }
      }
      if (done) break
    }
    throw new CourseChatStreamError('La conexión se interrumpió y la respuesta quedó incompleta. Intentá nuevamente.')
  } catch (error) {
    if (signal?.aborted) signal.throwIfAborted()
    if (error instanceof CourseChatStreamError) throw error
    throw new CourseChatStreamError('La conexión se interrumpió y la respuesta quedó incompleta. Intentá nuevamente.')
  } finally {
    signal?.removeEventListener('abort', abort)
    await reader.cancel().catch(() => {})
    reader.releaseLock()
  }
}
