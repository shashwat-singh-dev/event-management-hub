import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { PageLoader } from '../components/ui/Spinner'
import { useAuth } from '../context/useAuth'

/**
 * Wraps pages that need a login, and optionally one of the given roles.
 * This only controls what the user sees. The API checks every request again on the server.
 */
export default function ProtectedRoute({ roles }) {
  const { isAuthenticated, loading, user } = useAuth()
  const location = useLocation()

  if (loading) return <PageLoader label="Checking your session..." />
  if (!isAuthenticated) return <Navigate to="/login" replace state={{ from: location }} />
  if (roles && !roles.some((role) => user.roles.includes(role))) return <Navigate to="/forbidden" replace />

  return <Outlet />
}
