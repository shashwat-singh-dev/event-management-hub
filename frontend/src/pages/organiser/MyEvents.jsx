import { useState } from 'react'
import { Link } from 'react-router-dom'
import { CalendarDays, Eye, Pencil, PlusCircle, UserCheck } from 'lucide-react'
import Alert from '../../components/ui/Alert'
import Badge from '../../components/ui/Badge'
import Button from '../../components/ui/Button'
import ConfirmDialog from '../../components/ui/ConfirmDialog'
import EmptyState from '../../components/ui/EmptyState'
import { SelectField, TextField } from '../../components/ui/FormFields'
import Pagination from '../../components/ui/Pagination'
import { PageLoader } from '../../components/ui/Spinner'
import { useToast } from '../../context/useToast'
import { useApi } from '../../hooks/useApi'
import { getErrorMessage } from '../../services/apiClient'
import { manageEventService } from '../../services/manageEventService'
import { isFuture } from '../../utils/dates'
import { formatDateTime } from '../../utils/format'
import { eventStatusTone } from '../../utils/status'

const PAGE_SIZE = 10
const STATUSES = ['Draft', 'Published', 'Completed', 'Cancelled']

/** What the organiser may do next. These mirror the rules enforced by the API. */
function availableActions(event) {
  const actions = []
  if (event.status === 'Draft') {
    if (isFuture(event.startTimeUtc)) actions.push('publish')
    actions.push('delete')
  }
  if (event.status === 'Published') {
    if (event.confirmedCount === 0) actions.push('unpublish')
    actions.push('complete')
  }
  if (event.status === 'Draft' || event.status === 'Published') actions.push('cancel')
  return actions
}

const ACTIONS = {
  publish: {
    label: 'Publish',
    variant: 'primary',
    run: manageEventService.publish,
    done: 'Event published. Participants can now book it.',
  },
  unpublish: {
    label: 'Unpublish',
    variant: 'secondary',
    run: manageEventService.unpublish,
    done: 'Event moved back to draft.',
  },
  complete: {
    label: 'Mark completed',
    variant: 'secondary',
    run: manageEventService.complete,
    done: 'Event marked as completed.',
    confirm: { title: 'Mark this event as completed?', message: 'Registration closes and the event moves to your history. This cannot be undone.', tone: 'primary' },
  },
  cancel: {
    label: 'Cancel event',
    variant: 'secondary',
    run: manageEventService.cancel,
    done: 'Event cancelled. Registered participants were notified.',
    confirm: { title: 'Cancel this event?', message: 'All bookings are cancelled and everyone registered or waiting is notified. This cannot be undone.', tone: 'danger' },
  },
  delete: {
    label: 'Delete',
    variant: 'secondary',
    run: manageEventService.remove,
    done: 'Draft deleted.',
    confirm: { title: 'Delete this draft?', message: 'The draft is removed permanently.', tone: 'danger' },
  },
}

export default function MyEvents() {
  const toast = useToast()
  const [status, setStatus] = useState('')
  const [searchText, setSearchText] = useState('')
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [pending, setPending] = useState(null) // { event, key } waiting for confirmation
  const [busyId, setBusyId] = useState(null)

  const events = useApi(manageEventService.list, { search, status, page, pageSize: PAGE_SIZE })

  const apply = (event) => {
    event.preventDefault()
    setSearch(searchText.trim())
    setPage(1)
  }

  const perform = async (event, key) => {
    setBusyId(event.id)
    try {
      await ACTIONS[key].run(event.id)
      toast.success(ACTIONS[key].done)
    } catch (error) {
      toast.error(getErrorMessage(error))
    } finally {
      setBusyId(null)
      setPending(null)
      events.reload()
    }
  }

  const choose = (event, key) => (ACTIONS[key].confirm ? setPending({ event, key }) : perform(event, key))

  return (
    <div className="page">
      <div className="row-between page-head">
        <div>
          <h1 className="page-title">My events</h1>
          <p className="muted">Create, publish and manage your events.</p>
        </div>
        <Link to="/organiser/events/new" className="btn btn-primary">
          <PlusCircle size={18} /> Create event
        </Link>
      </div>

      <form className="filters card" onSubmit={apply}>
        <TextField label="Search" type="search" placeholder="Title or location" value={searchText} onChange={(e) => setSearchText(e.target.value)} />
        <SelectField
          label="Status"
          value={status}
          onChange={(e) => {
            setStatus(e.target.value)
            setPage(1)
          }}
        >
          <option value="">All statuses</option>
          {STATUSES.map((value) => (
            <option key={value} value={value}>
              {value}
            </option>
          ))}
        </SelectField>
        <div className="filters-actions">
          <Button type="submit">Search</Button>
        </div>
      </form>

      {events.error && <Alert tone="error">{getErrorMessage(events.error, 'Could not load your events.')}</Alert>}
      {events.loading && !events.data && <PageLoader label="Loading your events..." />}

      {events.data &&
        (events.data.items.length === 0 ? (
          <div className="card">
            <EmptyState
              icon={CalendarDays}
              title={search || status ? 'No events match' : 'You have no events yet'}
              message={search || status ? 'Try a different search or status.' : 'Create your first event and publish it when it is ready.'}
              action={
                !search &&
                !status && (
                  <Link to="/organiser/events/new" className="btn btn-primary">
                    Create event
                  </Link>
                )
              }
            />
          </div>
        ) : (
          <>
            <div className={`table-wrap ${events.loading ? 'is-refreshing' : ''}`}>
              <table>
                <thead>
                  <tr>
                    <th>Event</th>
                    <th>When</th>
                    <th>Status</th>
                    <th>Booked</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {events.data.items.map((event) => (
                    <tr key={event.id}>
                      <td>
                        <strong>{event.title}</strong>
                        <div className="muted small">
                          {event.categoryName} · {event.location}
                          {event.organiserName ? ` · ${event.organiserName}` : ''}
                        </div>
                      </td>
                      <td>{formatDateTime(event.startTimeUtc)}</td>
                      <td>
                        <Badge tone={eventStatusTone[event.status]}>{event.status}</Badge>
                      </td>
                      <td>
                        {event.confirmedCount} / {event.capacity}
                        {event.waitlistEnabled && <div className="muted small">Waitlist on</div>}
                      </td>
                      <td>
                        <div className="action-row">
                          <Link to={`/events/${event.id}`} className="btn btn-secondary btn-sm">
                            <Eye size={14} /> View
                          </Link>
                          {event.status !== 'Draft' && (
                            <Link to={`/organiser/events/${event.id}/participants`} className="btn btn-primary btn-sm">
                              <UserCheck size={14} /> Participants &amp; attendance
                            </Link>
                          )}
                          {(event.status === 'Draft' || event.status === 'Published') && (
                            <Link to={`/organiser/events/${event.id}/edit`} className="btn btn-secondary btn-sm">
                              <Pencil size={14} /> Edit
                            </Link>
                          )}
                          {availableActions(event).map((key) => (
                            <Button key={key} size="sm" variant={ACTIONS[key].variant} disabled={busyId === event.id} onClick={() => choose(event, key)}>
                              {ACTIONS[key].label}
                            </Button>
                          ))}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination page={page} pageSize={PAGE_SIZE} total={events.data.total} onChange={setPage} />
          </>
        ))}

      <ConfirmDialog
        open={Boolean(pending)}
        title={pending ? ACTIONS[pending.key].confirm.title : ''}
        message={pending ? ACTIONS[pending.key].confirm.message : ''}
        confirmLabel={pending ? ACTIONS[pending.key].label : 'Confirm'}
        tone={pending ? ACTIONS[pending.key].confirm.tone : 'danger'}
        loading={busyId !== null}
        onConfirm={() => perform(pending.event, pending.key)}
        onCancel={() => setPending(null)}
      />
    </div>
  )
}
