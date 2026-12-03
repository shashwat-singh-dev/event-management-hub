import { Navigate, Outlet } from 'react-router-dom'
import { PageLoader } from '../components/ui/Spinner'
import { useAuth } from '../context/useAuth'
import { homePathFor } from '../utils/roles'

/** For the login and register pages: someone who is already logged in goes to their dashboard instead. */
export default function GuestRoute() {
  const { isAuthenticated, loading, user } = useAuth()

  if (loading) return <PageLoader label="Checking your session..." />
  if (isAuthenticated) return <Navigate to={homePathFor(user.roles)} replace />

  return <Outlet />
}
