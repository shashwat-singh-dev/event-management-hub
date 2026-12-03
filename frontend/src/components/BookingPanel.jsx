import { useState } from 'react'
import { Link, useLocation } from 'react-router-dom'
import Alert from './ui/Alert'
import Button from './ui/Button'
import ConfirmDialog from './ui/ConfirmDialog'
import { useAuth } from '../context/useAuth'
import { useToast } from '../context/useToast'
import { bookingService } from '../services/bookingService'
import { announceNotificationChange } from '../services/notificationService'
import { getErrorMessage } from '../services/apiClient'
import { ROLES } from '../utils/roles'
import { isFuture } from '../utils/dates'

/** Everything a visitor can do about registering for one event, chosen from their current situation. */
export default function BookingPanel({ event, myStatus, statusLoading, onChanged }) {
  const { isAuthenticated, hasRole } = useAuth()
  const toast = useToast()
  const location = useLocation()
  const [busy, setBusy] = useState(false)
  const [confirmCancel, setConfirmCancel] = useState(false)

  // Runs one action, shows the result, then refreshes the page data (it may have changed meanwhile).
  const run = async (action, successMessage) => {
    setBusy(true)
    try {
      await action()
      toast.success(successMessage)
    } catch (error) {
      toast.error(getErrorMessage(error))
    } finally {
      setBusy(false)
      setConfirmCancel(false)
      onChanged()
      announceNotificationChange()
    }
  }

  if (event.status === 'Draft') {
    return <Alert tone="info">This event is a draft. Participants cannot see it until you publish it.</Alert>
  }
  if (event.status === 'Cancelled') return <Alert tone="error">This event has been cancelled.</Alert>
  if (event.status === 'Completed') return <Alert tone="info">This event has finished.</Alert>

  if (!isAuthenticated) {
    return (
      <div className="panel-stack">
        <p>Log in to book your seat.</p>
        <Link to="/login" state={{ from: location }} className="btn btn-primary btn-block">
          Log in to book
        </Link>
        <Link to="/register" className="btn btn-secondary btn-block">
          Create an account
        </Link>
      </div>
    )
  }

  if (!hasRole(ROLES.PARTICIPANT)) {
    return (
      <Alert tone="info">
        {event.canManage ? 'You manage this event. Use the organiser area to edit it.' : 'Booking is available to participant accounts.'}
      </Alert>
    )
  }

  if (statusLoading && !myStatus) return <p className="muted">Checking your registration...</p>

  if (myStatus?.isBooked) {
    return (
      <div className="panel-stack">
        <Alert tone="success" title="You are registered">
          A seat is reserved for you. Find it under My bookings.
        </Alert>
        {isFuture(event.startTimeUtc) && (
          <Button variant="secondary" className="btn-block" onClick={() => setConfirmCancel(true)} disabled={busy}>
            Cancel my booking
          </Button>
        )}
        <ConfirmDialog
          open={confirmCancel}
          title="Cancel your booking?"
          message={`Your seat for "${event.title}" will be released${event.waitlistEnabled ? ' and offered to the next person on the waitlist' : ''}.`}
          confirmLabel="Yes, cancel booking"
          loading={busy}
          onConfirm={() => run(() => bookingService.cancel(myStatus.bookingId), 'Your booking was cancelled.')}
          onCancel={() => setConfirmCancel(false)}
        />
      </div>
    )
  }

  if (myStatus?.isOnWaitlist) {
    return (
      <div className="panel-stack">
        <Alert tone="info" title={`You are number ${myStatus.waitlistPosition} on the waitlist`}>
          If a seat opens up you are registered automatically and notified.
        </Alert>
        <Button variant="secondary" className="btn-block" loading={busy} onClick={() => run(() => bookingService.leaveWaitlist(event.id), 'You left the waitlist.')}>
          Leave the waitlist
        </Button>
      </div>
    )
  }

  if (!event.isRegistrationOpen) return <Alert tone="warning">Registration for this event is closed.</Alert>

  if (event.isFull) {
    return event.waitlistEnabled ? (
      <div className="panel-stack">
        <Alert tone="warning" title="This event is full">
          Join the waitlist and you will get a seat automatically if someone cancels.
        </Alert>
        <Button className="btn-block" loading={busy} onClick={() => run(() => bookingService.joinWaitlist(event.id), 'You joined the waitlist.')}>
          Join the waitlist
        </Button>
      </div>
    ) : (
      <Alert tone="error" title="This event is full">
        There is no waitlist for this event.
      </Alert>
    )
  }

  return (
    <Button className="btn-block btn-lg" loading={busy} onClick={() => run(() => bookingService.book(event.id), 'You are registered. See you there!')}>
      Book my seat
    </Button>
  )
}
