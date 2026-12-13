import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { currentUser, login, logout } from './api'
import type { User } from './api'

export default function App() {
  const [user, setUser] = useState<User | null>(null)
  const [checking, setChecking] = useState(true)
  const [busy, setBusy] = useState(false)
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [visible, setVisible] = useState(false)
  const [error, setError] = useState('')
  const [section, setSection] = useState(1)

  useEffect(() => {
    let active = true
    currentUser().then(value => { if (active) setUser(value) })
      .catch(e => { if (active) setError(e.message) })
      .finally(() => { if (active) setChecking(false) })
    return () => { active = false }
  }, [])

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
      setSection(1)
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo cerrar sesión.') }
    finally { setBusy(false) }
  }

  if (!checking && user) return <div className="dashboard">
    <header className="dashboard-header">
      <a className="campus-name" href="#inicio" onClick={() => setSection(1)}>Cátedra <span>Análisis de Sistemas</span></a>
      <nav className="dashboard-nav" aria-label="Menú principal">
        {[1, 2, 3].map(number => <a key={number} href={`#link-${number}`} aria-current={section === number ? 'page' : undefined} onClick={() => setSection(number)}>Link {number}</a>)}
        <button onClick={signOut} disabled={busy}>{busy ? 'Cerrando sesión…' : 'Cerrar sesión'} <span aria-hidden="true">↗</span></button>
      </nav>
    </header>
    <main className="dashboard-main" id={`link-${section}`}>
      <div className="dashboard-greeting"><span className="eyebrow">NUESTRO ESPACIO DE APRENDIZAJE</span><p>Hola, {user.username}.</p></div>
      {error && <p className="error" role="alert">{error}</p>}
      {section === 1 ? <section className="collaboration" aria-labelledby="collaboration-title">
        <span className="eyebrow">APRENDEMOS EN COMUNIDAD</span>
        <h1 id="collaboration-title">Tu próxima idea puede ser<br /><em>nuestro próximo proyecto.</em></h1>
        <p>Aprender también es compartir. Sumate al proyecto en GitHub: proponé una idea, contá qué podemos mejorar o animate a aportar código. Cada contribución nos ayuda a crecer juntos.</p>
        <a className="github-link" href="https://github.com/pmlerda/FirstNet" target="_blank" rel="noopener noreferrer">Colaborar en GitHub <span aria-hidden="true">↗</span></a>
        <p className="repository-note">Si todavía no tenés acceso al repositorio, pedíselo a la cátedra.</p>
      </section> : <section className="section-placeholder" aria-labelledby="section-title">
        <span className="eyebrow">ESPACIO PARA CONSTRUIR</span>
        <h1 id="section-title">Link {section}</h1>
        <p>Esta sección está lista para sumar las próximas actividades de la cátedra.</p>
      </section>}
    </main>
    <footer className="dashboard-footer"><span>UTN · Trabajo práctico integrador</span><span>Aprender haciendo. Crecer compartiendo.</span></footer>
  </div>

  return <main className="layout">
    <section className="story" aria-label="Presentación del proyecto">
      <div className="story-content">
        <h1>Cátedra<br />Análisis de<br /><em>Sistemas.</em></h1>
        <p>Un espacio para aprender, construir<br className="desktop" /> y transformar ideas en proyectos.</p>
        <div className="orbit" aria-hidden="true"><span /><span /><span /></div>
      </div>
      <footer><span>UTN · Trabajo práctico integrador</span><span>01 / Acceso</span></footer>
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
            <div className="password-field"><input id="password" name="password" type={visible ? 'text' : 'password'} autoComplete="current-password" placeholder="Ingresá tu contraseña" value={password} onChange={e => setPassword(e.target.value)} required maxLength={200} disabled={busy} /><button type="button" onClick={() => setVisible(!visible)} aria-label={visible ? 'Ocultar contraseña' : 'Mostrar contraseña'} aria-pressed={visible}>{visible ? 'Ocultar' : 'Ver'}</button></div>
            {error && <p className="error" role="alert">{error}</p>}
            <button className="primary" type="submit" disabled={busy}>{busy ? 'Ingresando…' : 'Iniciar sesión'}<span aria-hidden="true">↗</span></button>
          </form>
        </>}
      </div>
      <footer>Aprender haciendo.</footer>
    </section>
  </main>
}
