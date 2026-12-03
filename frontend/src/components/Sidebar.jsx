import { NavLink } from 'react-router-dom'
import { NAVIGATION } from '../config/navigation'
import { ROLE_LABELS, primaryRole } from '../utils/roles'
import Brand from './Brand'

export default function Sidebar({ user, open, onNavigate }) {
  const role = primaryRole(user.roles)
  const items = NAVIGATION[role] ?? []

  return (
    <aside className={`sidebar ${open ? 'is-open' : ''}`}>
      <div className="sidebar-brand">
        <Brand light />
      </div>
      <p className="sidebar-role">{ROLE_LABELS[role] ?? 'Account'}</p>
      <nav className="sidebar-nav" aria-label="Dashboard">
        {items.map(({ to, label, icon: Icon, end }) => (
          <NavLink key={to} to={to} end={end} onClick={onNavigate}>
            <Icon size={18} aria-hidden="true" />
            {label}
          </NavLink>
        ))}
      </nav>
    </aside>
  )
}
