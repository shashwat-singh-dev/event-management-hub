import { useState } from 'react'
import { Link } from 'react-router-dom'
import { CalendarCheck, Download, Hourglass, Percent, Ticket, UserCheck } from 'lucide-react'
import Alert from '../../components/ui/Alert'
import BarList from '../../components/BarList'
import Badge from '../../components/ui/Badge'
import Button from '../../components/ui/Button'
import { SelectField } from '../../components/ui/FormFields'
import { PageLoader } from '../../components/ui/Spinner'
import StatCard from '../../components/ui/StatCard'
import { useToast } from '../../context/useToast'
import { useApi } from '../../hooks/useApi'
import { getErrorMessage } from '../../services/apiClient'
import { manageEventService } from '../../services/manageEventService'
import { reportService } from '../../services/reportService'
import { formatDate, formatDateTime } from '../../utils/format'
import { eventStatusTone } from '../../utils/status'

const percent = (value) => `${Math.round(value * 10) / 10}%`

function RegistrationsChart({ days }) {
  const max = Math.max(1, ...days.map((day) => day.count))
  return (
    <div className="day-chart" role="img" aria-label="Registrations per day for the last 14 days">
      {days.map((day) => (
        <div key={day.date} className="day-col" title={`${formatDate(day.date)}: ${day.count}`}>
          <span className="day-count">{day.count || ''}</span>
          <span className="day-bar" style={{ height: `${(day.count / max) * 100}%` }} />
          <span className="day-label">{new Date(day.date).getUTCDate()}</span>
        </div>
      ))}
    </div>
  )
}

function Overall() {
  const dashboard = useApi(reportService.dashboard)
  const data = dashboard.data

  if (dashboard.error) return <Alert tone="error">{getErrorMessage(dashboard.error, 'Could not load the overview.')}</Alert>
  if (!data) return <PageLoader label="Loading the overview..." />

  const totalRegistrations = data.registrationsLast14Days.reduce((sum, day) => sum + day.count, 0)

  return (
    <>
      <div className="grid grid-3 spaced">
        <StatCard label="Total events" value={data.totalEvents} hint={`${data.upcomingPublishedEvents} upcoming and published`} icon={CalendarCheck} tone="brand" />
        <StatCard label="Confirmed bookings" value={data.confirmedBookings} hint={`${data.cancelledBookings} cancelled`} icon={Ticket} tone="success" />
        <StatCard label="On waitlists" value={data.waitlistWaiting} icon={Hourglass} tone="warning" />
        <StatCard label="Seats filled" value={percent(data.fillRatePercent)} hint="Published and completed events" icon={Percent} tone="brand" />
        <StatCard label="Attended" value={data.attendancePresent} hint={`${data.attendanceAbsent} marked absent`} icon={UserCheck} tone="success" />
      </div>

      <div className="grid grid-2 spaced">
        <section className="card">
          <h2 className="section-heading">Registrations, last 14 days</h2>
          <p className="muted small">{totalRegistrations} in total</p>
          <RegistrationsChart days={data.registrationsLast14Days} />
        </section>
        <section className="card">
          <h2 className="section-heading">Events by status</h2>
          <BarList items={data.eventsByStatus.map((row) => ({ name: row.name, value: row.count }))} />
        </section>
        <section className="card">
          <h2 className="section-heading">Most booked events</h2>
          <BarList
            empty="No bookings yet."
            items={data.topEvents.map((row) => ({ key: row.eventId, name: row.title, value: row.confirmedCount, capacity: row.capacity }))}
            valueLabel={(item) => `${item.value} / ${item.capacity}`}
          />
        </section>
        <section className="card">
          <h2 className="section-heading">Bookings by category</h2>
          <BarList empty="No bookings yet." items={data.bookingsByCategory.map((row) => ({ name: row.name, value: row.count }))} />
        </section>
      </div>
    </>
  )
}

function EventReport() {
  const toast = useToast()
  const events = useApi(manageEventService.list, { pageSize: 100 })
  const [eventId, setEventId] = useState('')
  const [downloading, setDownloading] = useState(false)
  const report = useApi(reportService.eventReport, { id: eventId }, { enabled: Boolean(eventId) })

  const download = async () => {
    setDownloading(true)
    try {
      await reportService.downloadParticipants(eventId)
    } catch (error) {
      toast.error(getErrorMessage(error, 'Could not download the participant list.'))
    } finally {
      setDownloading(false)
    }
  }

  const data = report.data

  return (
    <section className="card">
      <h2 className="section-heading">Event report</h2>
      {events.error && <Alert tone="error">{getErrorMessage(events.error, 'Could not load your events.')}</Alert>}
      <SelectField label="Choose an event" value={eventId} onChange={(e) => setEventId(e.target.value)} disabled={!events.data}>
        <option value="">{events.data && events.data.items.length === 0 ? 'You have no events yet' : 'Select an event'}</option>
        {events.data?.items.map((event) => (
          <option key={event.id} value={event.id}>
            {event.title} ({event.status})
          </option>
        ))}
      </SelectField>

      {eventId && report.error && <Alert tone="error">{getErrorMessage(report.error, 'Could not load this report.')}</Alert>}
      {eventId && report.loading && !data && <PageLoader label="Loading the report..." />}

      {eventId && data && (
        <div className={report.loading ? 'is-refreshing' : ''}>
          <div className="row-between">
            <div>
              <strong>{data.title}</strong> <Badge tone={eventStatusTone[data.status]}>{data.status}</Badge>
              <div className="muted small">{formatDateTime(data.startTimeUtc)}</div>
            </div>
            <div className="action-row">
              <Link to={`/organiser/events/${eventId}/participants`} className="btn btn-primary btn-sm">
                <UserCheck size={14} /> Mark attendance
              </Link>
              <Button variant="secondary" size="sm" loading={downloading} onClick={download}>
                <Download size={14} /> Participants CSV
              </Button>
            </div>
          </div>

          <div className="grid grid-3 spaced">
            <StatCard label="Fill rate" value={percent(data.fillRatePercent)} hint={`${data.confirmedBookings} of ${data.capacity} seats`} icon={Percent} tone="brand" />
            <StatCard label="Cancellation rate" value={percent(data.cancellationRatePercent)} hint={`${data.cancelledBookings} cancelled`} icon={Ticket} tone="warning" />
            <StatCard label="Attendance rate" value={percent(data.attendanceRatePercent)} hint="Of confirmed bookings" icon={UserCheck} tone="success" />
          </div>

          <div className="grid grid-2">
            <div>
              <h3 className="section-heading">Attendance</h3>
              <BarList
                items={[
                  { name: 'Present', value: data.attendancePresent },
                  { name: 'Absent', value: data.attendanceAbsent },
                  { name: 'Not marked', value: data.attendanceNotMarked },
                ]}
              />
            </div>
            <div>
              <h3 className="section-heading">Waitlist</h3>
              <BarList
                items={[
                  { name: 'Still waiting', value: data.waitlistWaiting },
                  { name: 'Promoted to a seat', value: data.waitlistPromoted },
                ]}
              />
            </div>
          </div>
        </div>
      )}
    </section>
  )
}

export default function Reports() {
  return (
    <div className="page">
      <h1 className="page-title">Reports</h1>
      <p className="muted">How your events are doing.</p>
      <Overall />
      <EventReport />
    </div>
  )
}
