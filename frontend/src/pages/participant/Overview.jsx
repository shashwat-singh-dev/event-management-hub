import { Link } from 'react-router-dom'
import { Bell, CalendarCheck, CalendarDays, Clock } from 'lucide-react'
import NotificationItem from '../../components/NotificationItem'
import Alert from '../../components/ui/Alert'
import EmptyState from '../../components/ui/EmptyState'
import StatCard from '../../components/ui/StatCard'
import { useAuth } from '../../context/useAuth'
import { useApi } from '../../hooks/useApi'
import { bookingService } from '../../services/bookingService'
import { notificationService } from '../../services/notificationService'
import { formatDateTime } from '../../utils/format'

export default function Overview() {
  const { user } = useAuth()
  const upcoming = useApi(bookingService.mine, { upcomingOnly: true, pageSize: 5 })
  const waitlist = useApi(bookingService.myWaitlist)
  const unread = useApi(notificationService.unreadCount)
  const recent = useApi(notificationService.list, { pageSize: 4 })

  const failed = upcoming.error || waitlist.error || unread.error || recent.error

  return (
    <div className="page">
      <h1 className="page-title">Hello, {user.fullName}</h1>
      <p className="muted">Here is what is coming up for you.</p>

      {failed && <Alert tone="error">Some information could not be loaded. Refresh the page to try again.</Alert>}

      <div className="grid grid-3 spaced">
        <StatCard label="Upcoming events" value={upcoming.data?.total ?? '-'} icon={CalendarCheck} tone="brand" />
        <StatCard label="On a waitlist" value={waitlist.data?.length ?? '-'} icon={Clock} tone="warning" />
        <StatCard label="Unread notifications" value={unread.data?.count ?? '-'} icon={Bell} tone="success" />
      </div>

      <div className="grid grid-2 spaced">
        <section className="card">
          <div className="row-between">
            <h2 className="section-heading">Your next events</h2>
            <Link to="/participant/bookings">View all</Link>
          </div>
          {upcoming.data && upcoming.data.items.length === 0 ? (
            <EmptyState
              icon={CalendarDays}
              title="Nothing booked yet"
              message="Find an event you like and reserve your seat."
              action={
                <Link to="/events" className="btn btn-primary btn-sm">
                  Browse events
                </Link>
              }
            />
          ) : (
            <ul className="plain-list">
              {(upcoming.data?.items ?? []).map((booking) => (
                <li key={booking.id}>
                  <Link to={`/events/${booking.eventId}`}>
                    <strong>{booking.eventTitle}</strong>
                  </Link>
                  <span className="muted small">{formatDateTime(booking.eventStartTimeUtc)}</span>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="card">
          <div className="row-between">
            <h2 className="section-heading">Latest notifications</h2>
            <Link to="/participant/notifications">View all</Link>
          </div>
          {recent.data && recent.data.items.length === 0 ? (
            <EmptyState icon={Bell} title="No notifications yet" message="Booking updates will show up here." />
          ) : (
            <ul className="notification-list compact">
              {(recent.data?.items ?? []).map((notification) => (
                <NotificationItem key={notification.id} notification={notification} />
              ))}
            </ul>
          )}
        </section>
      </div>
    </div>
  )
}
