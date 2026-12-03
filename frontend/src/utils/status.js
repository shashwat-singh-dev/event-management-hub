import { CalendarX, CheckCircle2, Clock, Bell, Sparkles, XCircle } from 'lucide-react'

export const eventStatusTone = { Draft: 'neutral', Published: 'success', Cancelled: 'danger', Completed: 'info' }
export const bookingStatusTone = { Confirmed: 'success', Cancelled: 'danger' }
export const attendanceTone = { Present: 'success', Absent: 'danger' }

/** Icon and colour for each kind of notification the API can send. */
export const NOTIFICATION_STYLES = {
  BookingConfirmed: { icon: CheckCircle2, tone: 'success' },
  BookingCancelled: { icon: XCircle, tone: 'danger' },
  WaitlistJoined: { icon: Clock, tone: 'info' },
  WaitlistPromoted: { icon: Sparkles, tone: 'success' },
  EventReminder: { icon: Bell, tone: 'info' },
  EventCancelled: { icon: CalendarX, tone: 'danger' },
}
