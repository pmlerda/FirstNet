import { useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { askTpiAssistant } from './api'

type Turn = { question: string; answer: string; provider: string; interactionId: string | null }

export default function AssistantPage() {
  const [conversationToken, setConversationToken] = useState<string | null>(null)
  const [supportsHistory, setSupportsHistory] = useState<boolean | null>(null)
  const [question, setQuestion] = useState('')
  const [turns, setTurns] = useState<Turn[]>([])
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const end = useRef<HTMLDivElement>(null)
  const mounted = useRef(true)
  useEffect(() => { mounted.current = true; return () => { mounted.current = false } }, [])
  useEffect(() => { end.current?.scrollIntoView({ block: 'nearest' }) }, [turns, busy])
  async function submit(event: FormEvent) {
    event.preventDefault()
    if (busy || !question.trim()) return
    const text = question.trim()
    setBusy(true); setError('')
    try {
      const result = await askTpiAssistant(text, conversationToken)
      if (mounted.current) {
        setTurns(previous => [...previous, { question: text, answer: result.answer, provider: result.provider, interactionId: result.interactionId }])
        setConversationToken(result.conversationToken); setSupportsHistory(result.supportsHistory); setQuestion('')
      }
    } catch (e) {
      if (mounted.current) setError(e instanceof Error ? e.message : 'No se pudo obtener una respuesta.')
    } finally { if (mounted.current) setBusy(false) }
  }
  return <section className="assistant-page" aria-labelledby="assistant-title">
    <div className="assistant-heading">
      <h1 id="assistant-title">Enunciado del TPI<em>.</em></h1>
      <button type="button" className="chat-reset" disabled={busy} onClick={() => {
        setTurns([]); setConversationToken(null); setQuestion(''); setError(''); setSupportsHistory(null)
      }}>Nueva conversación</button>
    </div>
    <p className="assistant-intro">Consultá el enunciado del TPI ClicREC — Dirección de Servicios al Vecino.</p>
    <div className="chat-window">
      <div className="chat-conversation" role="log" aria-live="polite" aria-busy={busy} aria-label="Conversación con el asistente">
        {turns.length === 0 && <p className="chat-empty">¿Qué querés consultar sobre el enunciado?</p>}
        {turns.map((turn, index) => <div className="chat-turn" key={index}>
          <p className="chat-text chat-question" aria-label="Tu consulta">{turn.question}</p>
          <div className="chat-reply">
            <p className="chat-text chat-answer" aria-label="Respuesta del asistente">{turn.answer}</p>
            <small className="chat-response-meta">
              <span>{turn.provider}</span>
              {turn.interactionId && <code title={turn.interactionId}>{turn.interactionId.slice(0, 20)}...</code>}
            </small>
          </div>
        </div>)}
        {busy && <p role="status">Preparando la respuesta…</p>}
        <div ref={end} />
      </div>
      {supportsHistory === false && <p className="chat-history-note">Cada pregunta es independiente con la configuración actual.</p>}
      <form className="chat-composer" onSubmit={submit}>
        <label htmlFor="assistant-question">Tu consulta</label>
        <div className="chat-input-row">
          <textarea id="assistant-question" rows={2} maxLength={2000} placeholder="Escribí tu pregunta…" value={question} onChange={event => setQuestion(event.target.value)} onKeyDown={event => {
            if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing && event.keyCode !== 229) {
              event.preventDefault()
              event.currentTarget.form?.requestSubmit()
            }
          }} disabled={busy} required />
          <button type="submit" className="chat-send" disabled={busy || !question.trim()} aria-label="Enviar consulta"><svg aria-hidden="true" viewBox="0 0 24 24" width="21" height="21" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round"><path d="m12 19 0-14m-6 6 6-6 6 6" /></svg></button>
        </div>
        {error && <p className="error" role="alert">{error}</p>}
      </form>
    </div>
  </section>
}
