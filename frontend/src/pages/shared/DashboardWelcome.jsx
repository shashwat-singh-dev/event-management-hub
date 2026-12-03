import { Clock, Mail, ShieldCheck } from 'lucide-react'
import { useAuth } from '../../context/useAuth'
import { ROLE_LABELS, primaryRole } from '../../utils/roles'
import { formatDateTime } from '../../utils/format'

/** Shows the real signed-in session. Replaced by the role dashboards in later stages. */
export default function DashboardWelcome() {
  const { user, expiresAtUtc } = useAuth()
  const role = primaryRole(user.roles)

  return (
    <div className="page">
      <h1 className="page-title">Hello, {user.fullName}</h1>
      <p className="muted">You are signed in. This confirms the login, the role check and the API connection are working.</p>

      <div className="grid grid-3 spaced">
        <div className="card info-tile">
          <ShieldCheck size={22} aria-hidden="true" />
          <div>
            <p className="stat-label">Your role</p>
            <p className="stat-value-sm">{ROLE_LABELS[role] ?? '-'}</p>
          </div>
        </div>
        <div className="card info-tile">
          <Mail size={22} aria-hidden="true" />
          <div>
            <p className="stat-label">Signed in as</p>
            <p className="stat-value-sm">{user.email}</p>
          </div>
        </div>
        <div className="card info-tile">
          <Clock size={22} aria-hidden="true" />
          <div>
            <p className="stat-label">Session ends</p>
            <p className="stat-value-sm">{formatDateTime(expiresAtUtc)}</p>
          </div>
        </div>
      </div>
    </div>
  )
}
