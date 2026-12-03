import { useState } from 'react'
import { Link, Outlet } from 'react-router-dom'
import { LogOut, Menu, UserRound } from 'lucide-react'
import NotificationBell from '../components/NotificationBell'
import Sidebar from '../components/Sidebar'
import Button from '../components/ui/Button'
import { useAuth } from '../context/useAuth'
import { ROLES } from '../utils/roles'

export default function DashboardLayout() {
  const { user, logout, hasRole } = useAuth()
  const [menuOpen, setMenuOpen] = useState(false)

  return (
    <div className="dashboard">
      <Sidebar user={user} open={menuOpen} onNavigate={() => setMenuOpen(false)} />
      {menuOpen && <div className="sidebar-scrim" onClick={() => setMenuOpen(false)} aria-hidden="true" />}

      <div className="dashboard-body">
        <header className="topbar">
          <button type="button" className="icon-btn topbar-menu" onClick={() => setMenuOpen(true)} aria-label="Open menu">
            <Menu size={22} />
          </button>
          <div className="topbar-spacer" />
          {hasRole(ROLES.PARTICIPANT) && <NotificationBell />}
          <Link to="/profile" className="user-chip">
            <span className="avatar">
              <UserRound size={16} aria-hidden="true" />
            </span>
            <span className="user-chip-text">
              <strong>{user.fullName}</strong>
              <small>{user.email}</small>
            </span>
          </Link>
          <Button variant="ghost" size="sm" onClick={logout}>
            <LogOut size={16} /> Log out
          </Button>
        </header>
        <main className="dashboard-main">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
