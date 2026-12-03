import { Link } from 'react-router-dom'
import { formatDateTime } from '../utils/format'
import { NOTIFICATION_STYLES } from '../utils/status'

/** One notification row. Pass onMarkRead to show a "Mark as read" button for unread items. */
export default function NotificationItem({ notification, onMarkRead }) {
  const style = NOTIFICATION_STYLES[notification.type] ?? NOTIFICATION_STYLES.EventReminder
  const Icon = style.icon

  return (
    <li className={`notification ${notification.isRead ? '' : 'is-unread'}`}>
      <span className={`notification-icon stat-${style.tone === 'info' ? 'brand' : style.tone}`}>
        <Icon size={18} aria-hidden="true" />
      </span>
      <div className="notification-body">
        <p className="notification-title">
          {notification.title}
          {!notification.isRead && <span className="unread-dot" aria-label="Unread" />}
        </p>
        <p>{notification.message}</p>
        <p className="muted small">
          {formatDateTime(notification.createdAtUtc)}
          {notification.eventId && (
            <>
              {' '}
              &middot; <Link to={`/events/${notification.eventId}`}>View event</Link>
            </>
          )}
        </p>
      </div>
      {onMarkRead && !notification.isRead && (
        <button type="button" className="link-button" onClick={() => onMarkRead(notification.id)}>
          Mark as read
        </button>
      )}
    </li>
  )
}
