import { useEffect, useRef, useState } from 'react'

// Para sumar secciones al desplegable, agregar una entrada a esta lista.
export const navigationItems = [
  { id: 2, label: 'Link 2' },
  { id: 3, label: 'Link 3' },
]

type NavigationProps = {
  section: number
  onNavigate: (section: number) => void
  onSignOut: () => void
  signingOut: boolean
}

export default function Navigation({ section, onNavigate, onSignOut, signingOut }: NavigationProps) {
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

  return <nav className="dashboard-nav" aria-label="Menú principal">
    <a href="#home" aria-current={section === 1 ? 'page' : undefined} onClick={event => { event.preventDefault(); navigate(1) }}>Home</a>
    <div className="sections-menu" ref={container} onBlur={event => {
      if (!event.currentTarget.contains(event.relatedTarget)) setOpen(false)
    }}>
      <button className="sections-toggle" type="button" ref={toggle} aria-expanded={open} aria-controls="section-links" data-active={section !== 1 || undefined} onClick={() => setOpen(value => !value)}>Menú <span aria-hidden="true">⌄</span></button>
      <div className="section-links" id="section-links" hidden={!open}>
        <span className="menu-caption">SECCIONES</span>
        {navigationItems.map(item => <a key={item.id} href={`#link-${item.id}`} aria-current={section === item.id ? 'page' : undefined} onClick={event => { event.preventDefault(); navigate(item.id) }}>{item.label}<span aria-hidden="true">↗</span></a>)}
      </div>
    </div>
    <button type="button" className="signout-button" onClick={onSignOut} disabled={signingOut}>{signingOut ? 'Cerrando sesión…' : 'Cerrar sesión'} <span aria-hidden="true">↗</span></button>
  </nav>
}
