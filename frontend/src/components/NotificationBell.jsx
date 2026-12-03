import { useEffect } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { Bell } from 'lucide-react'
import { useApi } from '../hooks/useApi'
import { notificationService } from '../services/notificationService'

/** Bell with the unread count. Refreshes when the page changes or notifications are read. */
export default function NotificationBell() {
  const location = useLocation()
  const { data, reload } = useApi(notificationService.unreadCount, { path: location.pathname })
  const count = data?.count ?? 0

  useEffect(() => {
    window.addEventListener('ems:notifications-changed', reload)
    return () => window.removeEventListener('ems:notifications-changed', reload)
  }, [reload])

  return (
    <Link to="/participant/notifications" className="icon-btn bell" aria-label={count > 0 ? `Notifications, ${count} unread` : 'Notifications'}>
      <Bell size={20} />
      {count > 0 && <span className="bell-count">{count > 99 ? '99+' : count}</span>}
    </Link>
  )
}
