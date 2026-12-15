import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { publishMessage, receivedMessages } from './api'
import type { ReceivedMessage } from './api'

export default function MessagesPanel() {
  const [text, setText] = useState('')
  const [items, setItems] = useState<ReceivedMessage[]>([])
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
        const result = await receivedMessages(controller.signal)
        if (!controller.signal.aborted) { setItems(result); setRefreshError('') }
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
      setNotice('RabbitMQ confirmó el envío. El mensaje aparecerá abajo cuando lo consuma la aplicación.')
      setRefreshKey(value => value + 1)
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo enviar el mensaje.') }
    finally { setSending(false) }
  }

  return <section className="messages-panel" aria-labelledby="messages-title">
    <span className="eyebrow">APRENDER CON MENSAJES</span>
    <h1 id="messages-title">Enviar, recibir, <em>conectar.</em></h1>
    <p className="messages-intro">Escribí un mensaje. La aplicación lo publica en RabbitMQ y un consumidor lo recibe en segundo plano.</p>
    <form className="message-form" onSubmit={send} aria-busy={sending}>
      <label htmlFor="message-text">Tu mensaje</label>
      <textarea id="message-text" value={text} onChange={event => setText(event.target.value)} maxLength={1000} required disabled={sending} rows={3} placeholder="¿Qué te gustaría compartir hoy?" />
      <div className="message-actions"><span>{text.length} / 1000</span><button className="primary" disabled={sending || !text.trim()}>{sending ? 'Enviando…' : 'Publicar mensaje'}<span aria-hidden="true">↗</span></button></div>
    </form>
    {(error || refreshError) && <p className="error" role="alert">{error || refreshError}</p>}
    {notice && <p className="message-notice" role="status">{notice}</p>}
    <div className="inbox-heading"><h2>Tus mensajes recibidos</h2><span>Actualización automática</span></div>
    <p className="inbox-note">Esta bandeja es una demo en memoria: muestra tus mensajes consumidos por esta instancia y se vacía al reiniciar la API.</p>
    {loading ? <p role="status">Buscando mensajes…</p> : items.length === 0 ? <p className="empty-inbox">Todavía no hay mensajes recibidos. Enviá el primero.</p> :
      <ul className="message-list">{items.map(item => <li key={item.message.id}><span className="received-badge">Recibido</span><p>{item.message.text}</p><time dateTime={item.receivedAt}>{new Date(item.receivedAt).toLocaleString('es-AR')}</time></li>)}</ul>}
  </section>
}
