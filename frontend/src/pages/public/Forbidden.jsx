import { Link } from 'react-router-dom'
import { ShieldAlert } from 'lucide-react'
import EmptyState from '../../components/ui/EmptyState'
import { useAuth } from '../../context/useAuth'
import { homePathFor } from '../../utils/roles'

export default function Forbidden() {
  const { user, isAuthenticated } = useAuth()

  return (
    <div className="container section">
      <EmptyState
        icon={ShieldAlert}
        title="You do not have access to this page"
        message="Your account's role does not allow this. If you think this is a mistake, contact an administrator."
        action={
          <Link to={isAuthenticated ? homePathFor(user.roles) : '/'} className="btn btn-primary">
            {isAuthenticated ? 'Go to my dashboard' : 'Back to home'}
          </Link>
        }
      />
    </div>
  )
}
