import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Ticket } from 'lucide-react'
import Alert from '../../components/ui/Alert'
import Badge from '../../components/ui/Badge'
import Button from '../../components/ui/Button'
import ConfirmDialog from '../../components/ui/ConfirmDialog'
import EmptyState from '../../components/ui/EmptyState'
import Pagination from '../../components/ui/Pagination'
import { PageLoader } from '../../components/ui/Spinner'
import { useToast } from '../../context/useToast'
import { useApi } from '../../hooks/useApi'
import { getErrorMessage } from '../../services/apiClient'
import { bookingService } from '../../services/bookingService'
import { announceNotificationChange } from '../../services/notificationService'
import { isFuture } from '../../utils/dates'
import { formatDateTime } from '../../utils/format'
import { attendanceTone, bookingStatusTone } from '../../utils/status'

const PAGE_SIZE = 10

export default function MyBookings() {
  const toast = useToast()
  const [tab, setTab] = useState('upcoming')
  const [page, setPage] = useState(1)
  const [toCancel, setToCancel] = useState(null)
  const [busy, setBusy] = useState(false)

  const bookings = useApi(bookingService.mine, { upcomingOnly: tab === 'upcoming', page, pageSize: PAGE_SIZE })
  const waitlist = useApi(bookingService.myWaitlist)

  const changeTab = (next) => {
    setTab(next)
    setPage(1)
  }

  const cancelBooking = async () => {
    setBusy(true)
    try {
      await bookingService.cancel(toCancel.id)
      toast.success('Your booking was cancelled.')
    } catch (error) {
      toast.error(getErrorMessage(error))
    } finally {
      setBusy(false)
      setToCancel(null)
      bookings.reload()
      waitlist.reload()
      announceNotificationChange()
    }
  }

  const leaveWaitlist = async (entry) => {
    try {
      await bookingService.leaveWaitlist(entry.eventId)
      toast.success('You left the waitlist.')
    } catch (error) {
      toast.error(getErrorMessage(error))
    } finally {
      waitlist.reload()
    }
  }

  return (
    <div className="page">
      <h1 className="page-title">My bookings</h1>
      <p className="muted">Your registrations, past and upcoming.</p>

      <div className="tabs" role="tablist">
        <button type="button" role="tab" aria-selected={tab === 'upcoming'} className={tab === 'upcoming' ? 'is-active' : ''} onClick={() => changeTab('upcoming')}>
          Upcoming
        </button>
        <button type="button" role="tab" aria-selected={tab === 'all'} className={tab === 'all' ? 'is-active' : ''} onClick={() => changeTab('all')}>
          Booking history
        </button>
      </div>

      {bookings.error && <Alert tone="error">{getErrorMessage(bookings.error, 'Could not load your bookings.')}</Alert>}
      {bookings.loading && !bookings.data && <PageLoader label="Loading your bookings..." />}

      {bookings.data &&
        (bookings.data.items.length === 0 ? (
          <div className="card">
            <EmptyState
              icon={Ticket}
              title={tab === 'upcoming' ? 'No upcoming bookings' : 'No bookings yet'}
              message="When you register for an event it will appear here."
              action={
                <Link to="/events" className="btn btn-primary">
                  Browse events
                </Link>
              }
            />
          </div>
        ) : (
          <>
            <div className={`table-wrap ${bookings.loading ? 'is-refreshing' : ''}`}>
              <table>
                <thead>
                  <tr>
                    <th>Event</th>
                    <th>When</th>
                    <th>Location</th>
                    <th>Status</th>
                    <th>Attendance</th>
                    <th>
                      <span className="sr-only">Actions</span>
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {bookings.data.items.map((booking) => (
                    <tr key={booking.id}>
                      <td>
                        <Link to={`/events/${booking.eventId}`}>
                          <strong>{booking.eventTitle}</strong>
                        </Link>
                      </td>
                      <td>{formatDateTime(booking.eventStartTimeUtc)}</td>
                      <td>{booking.eventLocation}</td>
                      <td>
                        <Badge tone={bookingStatusTone[booking.status]}>{booking.status}</Badge>
                      </td>
                      <td>{booking.attendanceStatus ? <Badge tone={attendanceTone[booking.attendanceStatus]}>{booking.attendanceStatus}</Badge> : <span className="muted">-</span>}</td>
                      <td>
                        {booking.status === 'Confirmed' && isFuture(booking.eventStartTimeUtc) && (
                          <Button variant="secondary" size="sm" onClick={() => setToCancel(booking)}>
                            Cancel
                          </Button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination page={bookings.data.page} pageSize={bookings.data.pageSize} total={bookings.data.total} onChange={setPage} />
          </>
        ))}

      {waitlist.data && waitlist.data.length > 0 && (
        <section className="spaced">
          <h2 className="section-heading">Your waitlist places</h2>
          <div className="card">
            <ul className="plain-list">
              {waitlist.data.map((entry) => (
                <li key={entry.id} className="row-between">
                  <div>
                    <Link to={`/events/${entry.eventId}`}>
                      <strong>{entry.eventTitle}</strong>
                    </Link>
                    <p className="muted small">
                      Number {entry.position} in line &middot; {formatDateTime(entry.eventStartTimeUtc)}
                    </p>
                  </div>
                  <Button variant="secondary" size="sm" onClick={() => leaveWaitlist(entry)}>
                    Leave waitlist
                  </Button>
                </li>
              ))}
            </ul>
          </div>
        </section>
      )}

      <ConfirmDialog
        open={toCancel !== null}
        title="Cancel this booking?"
        message={toCancel ? `Your seat for "${toCancel.eventTitle}" will be released.` : ''}
        confirmLabel="Yes, cancel booking"
        loading={busy}
        onConfirm={cancelBooking}
        onCancel={() => setToCancel(null)}
      />
    </div>
  )
}
