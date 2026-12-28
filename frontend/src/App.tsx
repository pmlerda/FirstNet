import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { currentUser, login, logout } from './api'
import type { User } from './api'
import MessagesPanel from './MessagesPanel'
import AssistantPage from './AssistantPage'
import CourseChatPage from './CourseChatPage'
import Navigation, { navigationItems } from './Navigation'

function sectionFromHash() {
  return navigationItems.find(item => window.location.hash === `#link-${item.id}`)?.id ?? 1
}

export default function App() {
  const [user, setUser] = useState<User | null>(null)
  const [checking, setChecking] = useState(true)
  const [busy, setBusy] = useState(false)
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [visible, setVisible] = useState(false)
  const [error, setError] = useState('')
  const [section, setSection] = useState(sectionFromHash)

  useEffect(() => {
    let active = true
    currentUser().then(value => { if (active) setUser(value) })
      .catch(e => { if (active) setError(e.message) })
      .finally(() => { if (active) setChecking(false) })
    return () => { active = false }
  }, [])

  useEffect(() => {
    const updateSection = () => setSection(sectionFromHash())
    window.addEventListener('hashchange', updateSection)
    return () => window.removeEventListener('hashchange', updateSection)
  }, [])

  function navigate(destination: number) {
    setSection(destination)
    window.location.hash = destination === 1 ? 'home' : `link-${destination}`
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBusy(true)
    setError('')
    try { setUser(await login(username, password)); setPassword('') }
    catch (e) { setError(e instanceof Error ? e.message : 'No se pudo iniciar sesión.') }
    finally { setBusy(false) }
  }

  async function signOut() {
    setBusy(true)
    setError('')
    try {
      await logout()
      setUser(null)
      setUsername('')
      setPassword('')
      setVisible(false)
      navigate(1)
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo cerrar sesión.') }
    finally { setBusy(false) }
  }

  if (!checking && user) return <div className="dashboard">
    <header className="dashboard-header">
      <a className="campus-name" href="#home" onClick={event => { event.preventDefault(); navigate(1) }}>Cátedra <span>Análisis de Sistemas 2k6</span></a>
      <Navigation section={section} onNavigate={navigate} onSignOut={signOut} signingOut={busy} username={user.username} />
    </header>
    <main className="dashboard-main" id="main-content">
      {error && <p className="error" role="alert">{error}</p>}
      {section === 1 ? <section className="collaboration" aria-labelledby="collaboration-title">
        <span className="eyebrow">NUESTRO ESPACIO DE APRENDIZAJE · TRABAJO PRÁCTICO INTEGRADOR 2K6</span>
        <h1 id="collaboration-title">Del análisis a un proyecto<br /><em>que construimos juntos.</em></h1>
        <p>Durante el año desarrollaremos el <strong>Trabajo Práctico Integrador de Análisis de Sistemas 2K6</strong>. A partir de un proyecto que iremos definiendo, trabajaremos en sus casos de uso, plantillas, prototipos y diagramas de clases para transformar una necesidad en una propuesta de solución.</p>
        <p>Como desafío de la entrega final, buscaremos llevar parte de ese análisis al código: cada equipo podrá proponer e implementar una funcionalidad y contribuir a este proyecto de forma colaborativa mediante GitHub.</p>
        <p>También contaremos con una guía para trabajar con agentes de inteligencia artificial: cómo preparar una propuesta, desarrollar una funcionalidad basada en el análisis realizado y presentar una <em>pull request</em> para su revisión e integración.</p>
        <p className="collaboration-motto">Analizar, construir y compartir: cada aporte será parte del aprendizaje de todos.</p>
        <div className="collaboration-actions">
          <div className="guide-preview"><a className="guide-text-link" role="link" aria-disabled="true" aria-describedby="guide-availability">Guía para contribuir con IA</a><span id="guide-availability" className="assistant-status">Próximamente</span></div>
        </div>
      </section> : section === 2 ? <MessagesPanel key={user.username} /> : section === 3 ? <AssistantPage key={user.username} /> : <CourseChatPage key={user.username} />}
    </main>
    <footer className="dashboard-footer"><span>UTN · Trabajo práctico integrador 2k6</span><span>Aprender haciendo. Crecer compartiendo.</span></footer>
  </div>

  return <main className="layout">
    <section className="story" aria-label="Presentación del proyecto">
      <div className="story-content">
        <h1>Cátedra<br />Análisis de<br /><em>Sistemas 2k6.</em></h1>
        <p>Un espacio para aprender, construir<br className="desktop" /> y transformar ideas en proyectos.</p>
        <div className="orbit" aria-hidden="true"><span /><span /><span /></div>
      </div>
      <footer><span>UTN · Trabajo práctico integrador 2k6</span><span>01 / Acceso</span></footer>
    </section>

    <section className="access" aria-label="Acceso a la cuenta">
      <div className="top-note">PROYECTO ACADÉMICO <span>●</span></div>
      <div className="card">
        {checking ? <p role="status">Comprobando tu sesión…</p> : <>
          <span className="eyebrow">BIENVENIDO</span>
          <p className="subtitle">Ingresá tus datos para acceder a tu espacio.</p>
          <form onSubmit={submit} aria-busy={busy}>
            <label htmlFor="username">Usuario</label>
            <input id="username" name="username" autoComplete="username" placeholder="Ingresá tu usuario" value={username} onChange={e => setUsername(e.target.value)} required maxLength={100} disabled={busy} />
            <label htmlFor="password">Contraseña</label>
            <div className="password-field"><input id="password" name="password" type={visible ? 'text' : 'password'} autoComplete="current-password" placeholder="Ingresá tu contraseña" value={password} onChange={e => setPassword(e.target.value)} required maxLength={200} disabled={busy} /><button type="button" onClick={() => setVisible(!visible)} aria-label={visible ? 'Ocultar contraseña' : 'Mostrar contraseña'} aria-pressed={visible}><svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12Z" /><circle cx="12" cy="12" r="3" />{visible && <path d="m3 3 18 18" />}</svg></button></div>
            {error && <p className="error" role="alert">{error}</p>}
            <button className="primary" type="submit" disabled={busy}>{busy ? 'Ingresando…' : 'Iniciar sesión'}<span aria-hidden="true">↗</span></button>
          </form>
        </>}
      </div>
      <footer>Aprender haciendo.</footer>
    </section>
  </main>
}
