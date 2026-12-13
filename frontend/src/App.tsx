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
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo cerrar sesión.') }
    finally { setBusy(false) }
  }

  return <main className="layout">
    <section className="story" aria-label="FirstNet">
      <a className="brand" href="/" aria-label="FirstNet, inicio"><span className="brand-icon">F.</span> FirstNet</a>
      <div className="story-content">
        <span className="eyebrow">TU PRÓXIMO PASO</span>
        <h1>Todo empieza<br />con una<br /><em>conexión.</em></h1>
        <p>Un espacio para aprender, construir<br className="desktop" /> y transformar ideas en proyectos.</p>
        <div className="orbit" aria-hidden="true"><span /><span /><span /><b>F</b></div>
      </div>
      <footer><span>UTN · Trabajo práctico</span><span>01 / Acceso</span></footer>
    </section>

    <section className="access" aria-label="Acceso a la cuenta">
      <div className="top-note">PROYECTO ACADÉMICO <span>●</span></div>
      <div className="card">
        {checking ? <p role="status">Comprobando tu sesión…</p> : user ? <>
          <div className="welcome-icon" aria-hidden="true">✓</div>
          <span className="eyebrow">SESIÓN INICIADA</span>
          <h2>Hola, {user.username}<span className="accent">.</span></h2>
          <p className="subtitle">Ya estás dentro. Este es el inicio de tu proyecto.</p>
          <dl className="profile"><div><dt>Usuario</dt><dd>{user.username}</dd></div><div><dt>Rol</dt><dd>{user.role}</dd></div></dl>
          {error && <p className="error" role="alert">{error}</p>}
          <button className="primary" onClick={signOut} disabled={busy}>{busy ? 'Cerrando sesión…' : 'Cerrar sesión'}<span aria-hidden="true">↗</span></button>
        </> : <>
          <span className="eyebrow">BIENVENIDO A FIRSTNET</span>
          <h2>Volvé a conectar<span className="accent">.</span></h2>
          <p className="subtitle">Ingresá tus datos para acceder a tu espacio.</p>
          <form onSubmit={submit} aria-busy={busy}>
            <label htmlFor="username">Usuario</label>
            <input id="username" name="username" autoComplete="username" placeholder="Ingresá tu usuario" value={username} onChange={e => setUsername(e.target.value)} required maxLength={100} disabled={busy} />
            <label htmlFor="password">Contraseña</label>
            <div className="password-field"><input id="password" name="password" type={visible ? 'text' : 'password'} autoComplete="current-password" placeholder="Ingresá tu contraseña" value={password} onChange={e => setPassword(e.target.value)} required maxLength={200} disabled={busy} /><button type="button" onClick={() => setVisible(!visible)} aria-label={visible ? 'Ocultar contraseña' : 'Mostrar contraseña'} aria-pressed={visible}>{visible ? 'Ocultar' : 'Ver'}</button></div>
            {error && <p className="error" role="alert">{error}</p>}
            <button className="primary" type="submit" disabled={busy}>{busy ? 'Ingresando…' : 'Iniciar sesión'}<span aria-hidden="true">↗</span></button>
          </form>
          <div className="demo"><span className="demo-mark" aria-hidden="true">i</span><p>Cuenta de demostración<br /><strong>admin</strong><span className="divider">/</span><strong>admin</strong></p></div>
        </>}
      </div>
      <footer>FirstNet <span>·</span> Aprender haciendo.</footer>
    </section>
  </main>
}
