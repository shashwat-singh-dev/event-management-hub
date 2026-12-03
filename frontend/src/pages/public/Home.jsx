import { Link } from 'react-router-dom'
import { CalendarDays, ClipboardCheck, ShieldCheck, Ticket } from 'lucide-react'
import { useAuth } from '../../context/useAuth'
import { homePathFor } from '../../utils/roles'

const FEATURES = [
  {
    icon: CalendarDays,
    title: 'Discover events',
    text: 'Search and filter upcoming workshops, seminars and meet-ups, then see every detail before you register.',
  },
  {
    icon: Ticket,
    title: 'Register in one click',
    text: 'Seats are counted exactly, so you are never double-booked. If an event is full, join the waitlist and get a seat automatically.',
  },
  {
    icon: ClipboardCheck,
    title: 'Run events with confidence',
    text: 'Organisers publish events, watch registrations, mark attendance and export reports.',
  },
  {
    icon: ShieldCheck,
    title: 'Secure by design',
    text: 'Separate access for participants, organisers and administrators, enforced on the server.',
  },
]

export default function Home() {
  const { user, isAuthenticated } = useAuth()

  return (
    <>
      <section className="hero">
        <div className="container hero-inner">
          <p className="eyebrow">Event management for your organisation</p>
          <h1>Find it. Book it. Show up.</h1>
          <p className="hero-lead">
            One place to create events, register for them, and keep track of who attended. No more spreadsheets,
            e-mail chains or double bookings.
          </p>
          <div className="hero-actions">
            <Link to="/events" className="btn btn-primary btn-lg">
              Browse events
            </Link>
            {isAuthenticated ? (
              <Link to={homePathFor(user.roles)} className="btn btn-light btn-lg">
                Go to my dashboard
              </Link>
            ) : (
              <Link to="/register" className="btn btn-light btn-lg">
                Create a free account
              </Link>
            )}
          </div>
        </div>
      </section>

      <section className="container section">
        <h2 className="section-title">Everything you need in one place</h2>
        <div className="grid grid-4">
          {FEATURES.map(({ icon: Icon, title, text }) => (
            <article key={title} className="card feature">
              <span className="feature-icon">
                <Icon size={24} aria-hidden="true" />
              </span>
              <h3>{title}</h3>
              <p>{text}</p>
            </article>
          ))}
        </div>
      </section>
    </>
  )
}
