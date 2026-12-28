import { useEffect, useRef, useState } from 'react'

// Para sumar secciones al desplegable, agregar una entrada a esta lista.
export const navigationItems = [
  { id: 2, label: 'Mensajes' },
  { id: 3, label: 'Enunciado del TPI' },
  { id: 4, label: 'Chat de la cátedra' },
]

type NavigationProps = {
  section: number
  onNavigate: (section: number) => void
  onSignOut: () => void
  signingOut: boolean
  username: string
}

export default function Navigation({ section, onNavigate, onSignOut, signingOut, username }: NavigationProps) {
  const [open, setOpen] = useState(false)
  const container = useRef<HTMLDivElement>(null)
  const toggle = useRef<HTMLButtonElement>(null)

  useEffect(() => {
    if (!open) return
    function outsideClick(event: PointerEvent) {
      if (event.target instanceof Node && !container.current?.contains(event.target)) setOpen(false)
    }
    function escape(event: KeyboardEvent) {
      if (event.key === 'Escape') { setOpen(false); toggle.current?.focus() }
    }
    document.addEventListener('pointerdown', outsideClick)
    document.addEventListener('keydown', escape)
    return () => {
      document.removeEventListener('pointerdown', outsideClick)
      document.removeEventListener('keydown', escape)
    }
  }, [open])

  function navigate(destination: number) {
    setOpen(false)
    onNavigate(destination)
  }

  return <div className="header-actions">
    <nav className="dashboard-nav" aria-label="Menú principal">
    <div className="sections-menu" ref={container} onBlur={event => {
      if (!event.currentTarget.contains(event.relatedTarget)) setOpen(false)
    }}>
      <button className="sections-toggle" type="button" ref={toggle} aria-expanded={open} aria-controls="section-links" data-active={section !== 1 || undefined} onClick={() => setOpen(value => !value)}>Home <svg className="menu-icon" aria-hidden="true" viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round"><path d="M4 6h16M4 12h16M4 18h16" /></svg></button>
      <div className="section-links" id="section-links" hidden={!open}>
        <span className="menu-caption">SECCIONES</span>
        <a href="#home" aria-current={section === 1 ? 'page' : undefined} onClick={event => { event.preventDefault(); navigate(1) }}>Nuestro propósito<span aria-hidden="true">↗</span></a>
        {navigationItems.map(item => <a key={item.id} href={`#link-${item.id}`} aria-current={section === item.id ? 'page' : undefined} onClick={event => { event.preventDefault(); navigate(item.id) }}>{item.label}<span aria-hidden="true">↗</span></a>)}
        <div className="menu-session">
          <button type="button" className="signout-button" onClick={onSignOut} disabled={signingOut}>{signingOut ? 'Cerrando sesión…' : 'Cerrar sesión'} <span aria-hidden="true">↗</span></button>
        </div>
      </div>
    </div>
    </nav>
    <span className="session-greeting">Hola, {username}.</span>
  </div>
}
