import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { publishMessage, receivedMessages, sentMessages } from './api'
import type { ReceivedMessage } from './api'

export default function MessagesPanel() {
  const [text, setText] = useState('')
  const [sent, setSent] = useState<ReceivedMessage[]>([])
  const [received, setReceived] = useState<ReceivedMessage[]>([])
  const [sending, setSending] = useState(false)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [refreshError, setRefreshError] = useState('')
  const [notice, setNotice] = useState('')
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    let timer: ReturnType<typeof setTimeout> | undefined
    async function refresh() {
      try {
        const [outgoing, incoming] = await Promise.all([sentMessages(controller.signal), receivedMessages(controller.signal)])
        if (!controller.signal.aborted) { setSent(outgoing); setReceived(incoming); setRefreshError('') }
      } catch (e) {
        if (!controller.signal.aborted) setRefreshError(e instanceof Error ? e.message : 'No se pudieron consultar los mensajes.')
      } finally {
        if (!controller.signal.aborted) {
          setLoading(false)
          timer = setTimeout(refresh, 3000)
        }
      }
    }
    void refresh()
    return () => { controller.abort(); clearTimeout(timer) }
  }, [refreshKey])

  async function send(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSending(true); setError(''); setNotice('')
    try {
      await publishMessage(text)
      setText('')
      setNotice('Mensaje enviado a los demás usuarios.')
      setRefreshKey(value => value + 1)
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo enviar el mensaje.') }
    finally { setSending(false) }
  }

  return <section className="messages-panel" aria-labelledby="messages-title">
    <h1 id="messages-title">Mensajes<em>.</em></h1>
    <p className="messages-intro">Enviar un mensaje a todos los demás usuarios.</p>
    <form className="message-form" onSubmit={send} aria-busy={sending}>
      <label htmlFor="message-text">Tu mensaje</label>
      <div className="chat-input-row">
        <textarea id="message-text" value={text} onChange={event => setText(event.target.value)} maxLength={1000} required disabled={sending} rows={2} placeholder="Escribí tu mensaje…" />
        <button type="submit" className="chat-send" disabled={sending || !text.trim()} aria-label={sending ? 'Enviando mensaje…' : 'Enviar mensaje'} title={sending ? 'Enviando…' : 'Enviar mensaje'}>{sending ? <span aria-hidden="true">…</span> : <svg aria-hidden="true" viewBox="0 0 24 24" width="21" height="21" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round"><path d="m12 19 0-14m-6 6 6-6 6 6" /></svg>}</button>
      </div>
      <div className="message-actions"><span>{text.length} / 1000</span></div>
    </form>
    {(error || refreshError) && <p className="error" role="alert">{error || refreshError}</p>}
    {notice && <p className="message-notice" role="status">{notice}</p>}
    <div className="message-columns">
      <section aria-labelledby="sent-messages-title">
        <div className="inbox-heading"><h2 id="sent-messages-title">Mensajes enviados</h2></div>
        <MessageList items={sent} loading={loading} outgoing />
      </section>
      <section aria-labelledby="received-messages-title">
        <div className="inbox-heading"><h2 id="received-messages-title">Mensajes recibidos</h2></div>
        <MessageList items={received} loading={loading} />
      </section>
    </div>
  </section>
}

function MessageList({ items, loading, outgoing = false }: { items: ReceivedMessage[]; loading: boolean; outgoing?: boolean }) {
  if (loading) return <p role="status">Buscando mensajes…</p>
  if (items.length === 0) return <p className="empty-inbox">{outgoing ? 'Todavía no enviaste mensajes.' : 'Todavía no recibiste mensajes.'}</p>
  return <ul className="message-list">{items.map(item => <li key={item.message.id}>
    <div className="message-card-heading"><span className="received-badge">{outgoing ? 'Enviado' : 'Recibido'}</span><span className="message-participant">{outgoing ? 'Para todos los demás usuarios' : `De: ${item.message.sender}`}</span></div>
    <p>{item.message.text}</p>
    <time dateTime={outgoing ? item.message.sentAt : item.receivedAt}>{new Date(outgoing ? item.message.sentAt : item.receivedAt).toLocaleString('es-AR')}</time>
  </li>)}</ul>
}
