export default function AssistantPage() {
  return <section className="assistant-page" aria-labelledby="assistant-title">
    <div className="assistant-heading">
      <h1 id="assistant-title">Asistente de la cátedra<em>.</em></h1>
      <span className="assistant-status">Próximamente</span>
    </div>
    <p className="assistant-intro">Un espacio para hacer preguntas y explorar el material de la cátedra.</p>
    <div className="chat-window">
      <div className="chat-conversation" aria-label="Conversación con el asistente">
        <div className="chat-welcome">
          <span className="assistant-avatar" aria-hidden="true"><svg viewBox="0 0 24 24" width="23" height="23" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round"><path d="M20 11.5a7.5 7.5 0 0 1-7.5 7.5H5l-3 3V11.5A7.5 7.5 0 0 1 9.5 4h3A7.5 7.5 0 0 1 20 11.5Z" /><path d="M7 11h8M7 14h5" /></svg></span>
          <div className="chat-bubble"><span className="chat-speaker">Asistente de la cátedra</span><p>¿Qué te gustaría consultar?</p><p>Pronto podrás hacer preguntas sobre los temas y materiales de la cátedra desde este chat.</p></div>
        </div>
      </div>
      <div className="chat-composer">
        <label htmlFor="assistant-question">Tu consulta</label>
        <div className="chat-input-row">
          <textarea id="assistant-question" rows={2} maxLength={2000} placeholder="Escribí tu pregunta…" />
          <button type="button" className="chat-send" disabled aria-label="Enviar consulta"><svg aria-hidden="true" viewBox="0 0 24 24" width="21" height="21" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round"><path d="m12 19 0-14m-6 6 6-6 6 6" /></svg></button>
        </div>
      </div>
    </div>
  </section>
}
