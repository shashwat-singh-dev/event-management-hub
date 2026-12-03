import { Link } from 'react-router-dom'
import { CalendarDays, MapPin } from 'lucide-react'
import SeatsMeter from './SeatsMeter'
import Badge from './ui/Badge'
import { formatDateTime } from '../utils/format'

export default function EventCard({ event }) {
  const full = event.seatsLeft <= 0

  return (
    <article className="card event-card">
      <div className="event-card-top">
        <Badge tone="info">{event.categoryName}</Badge>
        {full && <Badge tone={event.waitlistEnabled ? 'warning' : 'danger'}>{event.waitlistEnabled ? 'Waitlist open' : 'Full'}</Badge>}
      </div>

      <h3>
        <Link to={`/events/${event.id}`}>{event.title}</Link>
      </h3>

      <ul className="event-meta">
        <li>
          <CalendarDays size={16} aria-hidden="true" /> {formatDateTime(event.startTimeUtc)}
        </li>
        <li>
          <MapPin size={16} aria-hidden="true" /> {event.location}
        </li>
      </ul>

      <SeatsMeter capacity={event.capacity} confirmedCount={event.confirmedCount} />

      <Link to={`/events/${event.id}`} className="btn btn-secondary btn-sm">
        View details
      </Link>
    </article>
  )
}
