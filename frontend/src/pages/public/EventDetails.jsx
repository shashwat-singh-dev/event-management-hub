import { Link, useParams } from 'react-router-dom'
import { ArrowLeft, CalendarDays, Clock, FolderOpen, MapPin, User } from 'lucide-react'
import BookingPanel from '../../components/BookingPanel'
import SeatsMeter from '../../components/SeatsMeter'
import Badge from '../../components/ui/Badge'
import EmptyState from '../../components/ui/EmptyState'
import { PageLoader } from '../../components/ui/Spinner'
import { useAuth } from '../../context/useAuth'
import { useApi } from '../../hooks/useApi'
import { bookingService } from '../../services/bookingService'
import { eventService } from '../../services/eventService'
import { ROLES } from '../../utils/roles'
import { formatDateTime } from '../../utils/format'
import { eventStatusTone } from '../../utils/status'

export default function EventDetails() {
  const { id } = useParams()
  const { isAuthenticated, hasRole } = useAuth()

  const event = useApi(eventService.get, { id })
  const isParticipant = isAuthenticated && hasRole(ROLES.PARTICIPANT)
  const myStatus = useApi(bookingService.myStatus, { eventId: id }, { enabled: isParticipant })

  const refresh = () => {
    event.reload()
    myStatus.reload()
  }

  if (event.error) {
    const missing = event.error.response?.status === 404
    return (
      <div className="container section">
        <div className="card">
          <EmptyState
            icon={FolderOpen}
            title={missing ? 'Event not found' : 'Could not load this event'}
            message={missing ? 'It may have been removed or is not published yet.' : 'Please check your connection and try again.'}
            action={
              <Link to="/events" className="btn btn-primary">
                Browse events
              </Link>
            }
          />
        </div>
      </div>
    )
  }

  if (!event.data) return <PageLoader label="Loading event..." />

  const e = event.data

  return (
    <div className="container section">
      <Link to="/events" className="back-link">
        <ArrowLeft size={16} /> All events
      </Link>

      <div className="details">
        <article className="card details-main">
          <div className="event-card-top">
            <Badge tone="info">{e.categoryName}</Badge>
            <Badge tone={eventStatusTone[e.status]}>{e.status}</Badge>
          </div>
          <h1>{e.title}</h1>

          <ul className="details-meta">
            <li>
              <CalendarDays size={18} aria-hidden="true" />
              <div>
                <strong>{formatDateTime(e.startTimeUtc)}</strong>
                <span>until {formatDateTime(e.endTimeUtc)}</span>
              </div>
            </li>
            <li>
              <MapPin size={18} aria-hidden="true" />
              <div>
                <strong>{e.location}</strong>
                <span>Location</span>
              </div>
            </li>
            <li>
              <User size={18} aria-hidden="true" />
              <div>
                <strong>{e.organiserName}</strong>
                <span>Organiser</span>
              </div>
            </li>
            {e.registrationDeadlineUtc && (
              <li>
                <Clock size={18} aria-hidden="true" />
                <div>
                  <strong>{formatDateTime(e.registrationDeadlineUtc)}</strong>
                  <span>Register before</span>
                </div>
              </li>
            )}
          </ul>

          <h2 className="details-heading">About this event</h2>
          <p className="details-description">{e.description || 'No description has been added yet.'}</p>
        </article>

        <aside className="card details-side">
          <SeatsMeter capacity={e.capacity} confirmedCount={e.confirmedCount} />
          {e.waitlistEnabled && <p className="muted small">A waitlist is available if the event fills up.</p>}
          <BookingPanel event={e} myStatus={myStatus.data} statusLoading={myStatus.loading} onChanged={refresh} />
        </aside>
      </div>
    </div>
  )
}
