import { useState } from 'react'
import { Bell } from 'lucide-react'
import NotificationItem from '../../components/NotificationItem'
import Alert from '../../components/ui/Alert'
import Button from '../../components/ui/Button'
import EmptyState from '../../components/ui/EmptyState'
import Pagination from '../../components/ui/Pagination'
import { PageLoader } from '../../components/ui/Spinner'
import { useToast } from '../../context/useToast'
import { useApi } from '../../hooks/useApi'
import { getErrorMessage } from '../../services/apiClient'
import { announceNotificationChange, notificationService } from '../../services/notificationService'

const PAGE_SIZE = 15

export default function Notifications() {
  const toast = useToast()
  const [unreadOnly, setUnreadOnly] = useState(false)
  const [page, setPage] = useState(1)

  const notifications = useApi(notificationService.list, { unreadOnly, page, pageSize: PAGE_SIZE })

  const afterChange = () => {
    notifications.reload()
    announceNotificationChange()
  }

  const markRead = async (id) => {
    try {
      await notificationService.markRead(id)
    } catch (error) {
      toast.error(getErrorMessage(error))
    } finally {
      afterChange()
    }
  }

  const markAllRead = async () => {
    try {
      await notificationService.markAllRead()
      toast.success('All notifications marked as read.')
    } catch (error) {
      toast.error(getErrorMessage(error))
    } finally {
      afterChange()
    }
  }

  const toggleUnread = (event) => {
    setUnreadOnly(event.target.checked)
    setPage(1)
  }

  return (
    <div className="page">
      <h1 className="page-title">Notifications</h1>
      <p className="muted">Updates about your bookings and waitlists.</p>

      <div className="toolbar">
        <label className="check">
          <input type="checkbox" checked={unreadOnly} onChange={toggleUnread} /> Unread only
        </label>
        <Button variant="secondary" size="sm" onClick={markAllRead}>
          Mark all as read
        </Button>
      </div>

      {notifications.error && <Alert tone="error">{getErrorMessage(notifications.error, 'Could not load notifications.')}</Alert>}
      {notifications.loading && !notifications.data && <PageLoader label="Loading notifications..." />}

      {notifications.data &&
        (notifications.data.items.length === 0 ? (
          <div className="card">
            <EmptyState icon={Bell} title={unreadOnly ? 'No unread notifications' : 'No notifications yet'} message="Booking confirmations and waitlist updates will appear here." />
          </div>
        ) : (
          <>
            <ul className={`card notification-list ${notifications.loading ? 'is-refreshing' : ''}`}>
              {notifications.data.items.map((notification) => (
                <NotificationItem key={notification.id} notification={notification} onMarkRead={markRead} />
              ))}
            </ul>
            <Pagination page={notifications.data.page} pageSize={notifications.data.pageSize} total={notifications.data.total} onChange={setPage} />
          </>
        ))}
    </div>
  )
}
