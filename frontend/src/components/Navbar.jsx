import { useState } from 'react'
import { Link, NavLink } from 'react-router-dom'
import { LayoutDashboard, LogOut, Menu, X } from 'lucide-react'
import Brand from './Brand'
import Button from './ui/Button'
import { useAuth } from '../context/useAuth'
import { homePathFor } from '../utils/roles'

export default function Navbar() {
  const { user, isAuthenticated, logout } = useAuth()
  const [open, setOpen] = useState(false)
  const close = () => setOpen(false)

  return (
    <header className="navbar">
      <div className="container navbar-inner">
        <Brand />

        <button type="button" className="icon-btn navbar-toggle" onClick={() => setOpen((value) => !value)} aria-label="Toggle menu" aria-expanded={open}>
          {open ? <X size={22} /> : <Menu size={22} />}
        </button>

        <nav className={`navbar-links ${open ? 'is-open' : ''}`}>
          <NavLink to="/" end onClick={close}>
            Home
          </NavLink>
          <NavLink to="/events" onClick={close}>
            Events
          </NavLink>

          <div className="navbar-actions">
            {isAuthenticated ? (
              <>
                <Link to={homePathFor(user.roles)} className="btn btn-secondary btn-sm" onClick={close}>
                  <LayoutDashboard size={16} /> Dashboard
                </Link>
                <Button variant="ghost" size="sm" onClick={() => { close(); logout() }}>
                  <LogOut size={16} /> Log out
                </Button>
              </>
            ) : (
              <>
                <Link to="/login" className="btn btn-ghost btn-sm" onClick={close}>
                  Log in
                </Link>
                <Link to="/register" className="btn btn-primary btn-sm" onClick={close}>
                  Sign up
                </Link>
              </>
            )}
          </div>
        </nav>
      </div>
    </header>
  )
}
