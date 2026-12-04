import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ArrowLeft, Check, Download, Users, X } from 'lucide-react'
import Alert from '../../components/ui/Alert'
import Badge from '../../components/ui/Badge'
import Button from '../../components/ui/Button'
import EmptyState from '../../components/ui/EmptyState'
import { SelectField, TextField } from '../../components/ui/FormFields'
import Pagination from '../../components/ui/Pagination'
import { PageLoader } from '../../components/ui/Spinner'
import StatCard from '../../components/ui/StatCard'
import { useToast } from '../../context/useToast'
import { useApi } from '../../hooks/useApi'
import { getErrorMessage } from '../../services/apiClient'
import { eventService } from '../../services/eventService'
import { participantService } from '../../services/participantService'
import { reportService } from '../../services/reportService'
import { formatDateTime } from '../../utils/format'
import { attendanceTone, eventStatusTone } from '../../utils/status'

const PAGE_SIZE = 25

export default function Participants() {
  const { id } = useParams()
  const toast = useToast()
  const [status, setStatus] = useState('Confirmed')
  const [searchText, setSearchText] = useState('')
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [selected, setSelected] = useState([])
  const [saving, setSaving] = useState(false)
  const [downloading, setDownloading] = useState(false)

  const event = useApi(eventService.get, { id })
  const participants = useApi(participantService.list, { id, status, search, page, pageSize: PAGE_SIZE })

  const canMark = event.data && ['Published', 'Completed'].includes(event.data.status)
  const rows = participants.data?.items ?? []
  const markable = rows.filter((row) => row.status === 'Confirmed')
  const allSelected = markable.length > 0 && markable.every((row) => selected.includes(row.bookingId))

  const counts = rows.reduce(
    (sum, row) => {
      if (row.status !== 'Confirmed') return sum
      if (row.attendanceStatus === 'Present') sum.present += 1
      else if (row.attendanceStatus === 'Absent') sum.absent += 1
      else sum.unmarked += 1
      return sum
    },
    { present: 0, absent: 0, unmarked: 0 },
  )

  const mark = async (bookingIds, value) => {
    setSaving(true)
    try {
      await participantService.markAttendance(id, bookingIds, value)
      toast.success(bookingIds.length === 1 ? `Marked ${value.toLowerCase()}.` : `${bookingIds.length} participants marked ${value.toLowerCase()}.`)
      setSelected([])
    } catch (error) {
      toast.error(getErrorMessage(error))
    } finally {
      setSaving(false)
      participants.reload()
    }
  }

  const download = async () => {
    setDownloading(true)
    try {
      await reportService.downloadParticipants(id)
    } catch (error) {
      toast.error(getErrorMessage(error, 'Could not download the participant list.'))
    } finally {
      setDownloading(false)
    }
  }

  const toggle = (bookingId) => setSelected((current) => (current.includes(bookingId) ? current.filter((x) => x !== bookingId) : [...current, bookingId]))
  const toggleAll = () => setSelected(allSelected ? [] : markable.map((row) => row.bookingId))
  const applySearch = (e) => {
    e.preventDefault()
    setSearch(searchText.trim())
    setPage(1)
    setSelected([])
  }

  return (
    <div className="page">
      <Link to="/organiser/events" className="back-link">
        <ArrowLeft size={16} /> My events
      </Link>

      {event.error && <Alert tone="error">{getErrorMessage(event.error, 'Could not load this event.')}</Alert>}
      {!event.data && !event.error && <PageLoader label="Loading..." />}

      {event.data && (
        <>
          <div className="row-between page-head">
            <div>
              <h1 className="page-title">Participants and attendance</h1>
              <p className="muted">
                <strong>{event.data.title}</strong> · {formatDateTime(event.data.startTimeUtc)} <Badge tone={eventStatusTone[event.data.status]}>{event.data.status}</Badge>
              </p>
            </div>
            <Button variant="secondary" size="sm" loading={downloading} onClick={download}>
              <Download size={14} /> Download CSV
            </Button>
          </div>

          {!canMark && <Alert tone="info">Attendance can only be marked for published or completed events. You can still see who has registered.</Alert>}

          {status === 'Confirmed' && participants.data && (
            <div className="grid grid-3 spaced">
              <StatCard label="Present" value={counts.present} icon={Check} tone="success" hint="On this page" />
              <StatCard label="Absent" value={counts.absent} icon={X} tone="danger" hint="On this page" />
              <StatCard label="Not marked" value={counts.unmarked} icon={Users} tone="warning" hint="On this page" />
            </div>
          )}

          <form className="filters card" onSubmit={applySearch}>
            <TextField label="Search" type="search" placeholder="Name or email" value={searchText} onChange={(e) => setSearchText(e.target.value)} />
            <SelectField
              label="Booking status"
              value={status}
              onChange={(e) => {
                setStatus(e.target.value)
                setPage(1)
                setSelected([])
              }}
            >
              <option value="Confirmed">Confirmed</option>
              <option value="Cancelled">Cancelled</option>
              <option value="">All</option>
            </SelectField>
            <div className="filters-actions">
              <Button type="submit">Search</Button>
            </div>
          </form>

          {canMark && selected.length > 0 && (
            <div className="bulk-bar" role="region" aria-label="Bulk attendance">
              <strong>{selected.length} selected</strong>
              <Button size="sm" disabled={saving} onClick={() => mark(selected, 'Present')}>
                <Check size={14} /> Mark present
              </Button>
              <Button size="sm" variant="secondary" disabled={saving} onClick={() => mark(selected, 'Absent')}>
                <X size={14} /> Mark absent
              </Button>
              <button type="button" className="link-button" onClick={() => setSelected([])}>
                Clear
              </button>
            </div>
          )}

          {participants.error && <Alert tone="error">{getErrorMessage(participants.error, 'Could not load participants.')}</Alert>}
          {participants.loading && !participants.data && <PageLoader label="Loading participants..." />}

          {participants.data &&
            (rows.length === 0 ? (
              <div className="card">
                <EmptyState icon={Users} title={search || status !== 'Confirmed' ? 'No participants match' : 'No one has registered yet'} message="Registered participants appear here as soon as they book." />
              </div>
            ) : (
              <>
                <div className={`table-wrap ${participants.loading ? 'is-refreshing' : ''}`}>
                  <table>
                    <thead>
                      <tr>
                        {canMark && (
                          <th className="check-col">
                            <input type="checkbox" aria-label="Select all on this page" checked={allSelected} onChange={toggleAll} disabled={markable.length === 0} />
                          </th>
                        )}
                        <th>Participant</th>
                        <th>Booked</th>
                        <th>Booking</th>
                        <th>Attendance</th>
                        {canMark && <th>Mark</th>}
                      </tr>
                    </thead>
                    <tbody>
                      {rows.map((row) => {
                        const isConfirmed = row.status === 'Confirmed'
                        return (
                          <tr key={row.bookingId}>
                            {canMark && (
                              <td className="check-col">
                                {isConfirmed && <input type="checkbox" aria-label={`Select ${row.fullName}`} checked={selected.includes(row.bookingId)} onChange={() => toggle(row.bookingId)} />}
                              </td>
                            )}
                            <td>
                              <strong>{row.fullName}</strong>
                              <div className="muted small">{row.email}</div>
                            </td>
                            <td>{formatDateTime(row.bookedAtUtc)}</td>
                            <td>
                              <Badge tone={isConfirmed ? 'success' : 'neutral'}>{row.status}</Badge>
                            </td>
                            <td>{isConfirmed ? <Badge tone={attendanceTone[row.attendanceStatus] ?? 'neutral'}>{row.attendanceStatus ?? 'Not marked'}</Badge> : <span className="muted">-</span>}</td>
                            {canMark && (
                              <td>
                                {isConfirmed && (
                                  <div className="action-row">
                                    <Button size="sm" variant={row.attendanceStatus === 'Present' ? 'primary' : 'secondary'} disabled={saving || row.attendanceStatus === 'Present'} onClick={() => mark([row.bookingId], 'Present')}>
                                      Present
                                    </Button>
                                    <Button size="sm" variant={row.attendanceStatus === 'Absent' ? 'primary' : 'secondary'} disabled={saving || row.attendanceStatus === 'Absent'} onClick={() => mark([row.bookingId], 'Absent')}>
                                      Absent
                                    </Button>
                                  </div>
                                )}
                              </td>
                            )}
                          </tr>
                        )
                      })}
                    </tbody>
                  </table>
                </div>
                <Pagination page={page} pageSize={PAGE_SIZE} total={participants.data.total} onChange={(next) => { setPage(next); setSelected([]) }} />
              </>
            ))}
        </>
      )}
    </div>
  )
}
