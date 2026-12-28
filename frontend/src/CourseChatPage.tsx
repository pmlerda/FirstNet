import { useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { streamCourseChat } from './courseChatApi'

type Turn = {
  id: number; question: string; answer: string
  status: 'streaming' | 'completed' | 'interrupted' | 'failed'
  provider?: string; interactionId?: string
}

export default function CourseChatPage() {
  const [question, setQuestion] = useState('')
  const [turns, setTurns] = useState<Turn[]>([])
  const [conversationToken, setConversationToken] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const request = useRef<AbortController | null>(null)
  const sequence = useRef(0)
  const mounted = useRef(true)
  const end = useRef<HTMLDivElement>(null)
  useEffect(() => {
    mounted.current = true
    return () => { mounted.current = false; request.current?.abort() }
  }, [])
  useEffect(() => { end.current?.scrollIntoView({ block: 'nearest' }) }, [turns])

  async function submit(event: FormEvent) {
    event.preventDefault()
    if (request.current || !question.trim()) return
    const controller = new AbortController()
    request.current = controller
    const id = ++sequence.current
    const text = question.trim()
    setQuestion(''); setError(''); setBusy(true)
    setTurns(previous => [...previous, { id, question: text, answer: '', status: 'streaming' }])
    try {
      for await (const item of streamCourseChat(text, conversationToken, controller.signal)) {
        if (!mounted.current || request.current !== controller) return
        if (item.type === 'delta') {
          setTurns(previous => previous.map(turn => turn.id === id ? { ...turn, answer: turn.answer + item.text } : turn))
        } else {
          // El historial avanza únicamente cuando el servidor confirma una respuesta completa.
          setConversationToken(item.conversationToken)
          setTurns(previous => previous.map(turn => turn.id === id ? { ...turn, status: 'completed',
            provider: item.provider, interactionId: item.interactionId } : turn))
        }
      }
    } catch (failure) {
      if (mounted.current && request.current === controller) {
        const stopped = controller.signal.aborted
        setTurns(previous => previous.map(turn => turn.id === id ? { ...turn, status: stopped ? 'interrupted' : 'failed' } : turn))
        if (!stopped) setError(failure instanceof Error ? failure.message : 'No se pudo completar la respuesta.')
      }
    } finally {
      if (request.current === controller) {
        request.current = null
        if (mounted.current) setBusy(false)
      }
    }
  }

  return <section className="assistant-page" aria-labelledby="course-chat-title">
    <div className="assistant-heading">
      <h1 id="course-chat-title">Chat de la cátedra<em>.</em></h1>
      <button className="chat-reset" type="button" disabled={busy} onClick={() => {
        setTurns([]); setConversationToken(null); setQuestion(''); setError('')
      }}>Nueva conversación</button>
    </div>
    <p className="assistant-intro">Consultá conceptos de Análisis de Sistemas y el enunciado del TPI.</p>
    <div className="chat-window">
      <div className="chat-conversation" role="log" aria-live="polite" aria-busy={busy} aria-label="Conversación del Chat de la cátedra">
        {turns.length === 0 && <p className="chat-empty">¿Qué querés consultar?</p>}
        {turns.map(turn => <div className="chat-turn" key={turn.id}>
          <p className="chat-text chat-question" aria-label="Tu consulta">{turn.question}</p>
          <div className="chat-reply">
            <p className="chat-text chat-answer" aria-label="Respuesta del asistente">{turn.answer ||
              (turn.status === 'streaming' ? 'Preparando la respuesta…' : '')}</p>
            {turn.status === 'completed' && <small className="chat-response-meta">
              <span>{turn.provider}</span>
              {turn.interactionId && <code title={turn.interactionId}>{turn.interactionId.slice(0, 20)}...</code>}
            </small>}
            {turn.status === 'interrupted' && <small className="chat-turn-status">Respuesta detenida.</small>}
            {turn.status === 'failed' && <small className="chat-turn-status">Respuesta incompleta.</small>}
          </div>
        </div>)}
        {busy && <p className="chat-stream-status" role="status">Recibiendo respuesta…</p>}
        <div ref={end} />
      </div>
      <form className="chat-composer" onSubmit={submit}>
        <label htmlFor="course-chat-question">Tu consulta</label>
        <div className="chat-input-row">
          <textarea id="course-chat-question" rows={2} maxLength={2000} placeholder="Escribí tu pregunta…" value={question}
            onChange={event => setQuestion(event.target.value)} disabled={busy} required onKeyDown={event => {
              if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing && event.keyCode !== 229) {
                event.preventDefault(); event.currentTarget.form?.requestSubmit()
              }
            }} />
          {busy ? <button className="chat-stop" type="button" onClick={() => request.current?.abort()}>Detener</button>
            : <button type="submit" className="chat-send" disabled={!question.trim()} aria-label="Enviar consulta">
              <svg aria-hidden="true" viewBox="0 0 24 24" width="21" height="21" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round"><path d="m12 19 0-14m-6 6 6-6 6 6" /></svg>
            </button>}
        </div>
        {error && <p className="error" role="alert">{error}</p>}
      </form>
    </div>
  </section>
}
