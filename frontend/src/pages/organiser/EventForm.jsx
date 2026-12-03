import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { ArrowLeft } from 'lucide-react'
import Alert from '../../components/ui/Alert'
import Button from '../../components/ui/Button'
import { SelectField, TextAreaField, TextField } from '../../components/ui/FormFields'
import { PageLoader } from '../../components/ui/Spinner'
import { useToast } from '../../context/useToast'
import { useApi } from '../../hooks/useApi'
import { getErrorMessage, getFieldErrors } from '../../services/apiClient'
import { eventService } from '../../services/eventService'
import { manageEventService } from '../../services/manageEventService'
import { fromInputValue, toInputValue } from '../../utils/format'

const EMPTY = {
  title: '',
  description: '',
  location: '',
  categoryId: '',
  startTime: '',
  endTime: '',
  deadline: '',
  capacity: '50',
  waitlistEnabled: true,
}

/** Same rules the API enforces, so most mistakes are caught before sending. */
function validate(form, bookedSeats) {
  const errors = {}
  const title = form.title.trim()
  if (title.length < 3) errors.title = 'Enter a title of at least 3 characters.'
  if (title.length > 200) errors.title = 'The title can be at most 200 characters.'
  if (!form.location.trim()) errors.location = 'Enter where the event takes place.'
  if (!form.categoryId) errors.categoryId = 'Choose a category.'
  if (form.description.length > 4000) errors.description = 'The description can be at most 4000 characters.'

  const capacity = Number(form.capacity)
  if (!Number.isInteger(capacity) || capacity < 1 || capacity > 100000) errors.capacity = 'Capacity must be a whole number from 1 to 100000.'
  else if (capacity < bookedSeats) errors.capacity = `Capacity cannot be lower than the ${bookedSeats} seats already booked.`

  const start = form.startTime ? new Date(form.startTime) : null
  const end = form.endTime ? new Date(form.endTime) : null
  const deadline = form.deadline ? new Date(form.deadline) : null
  if (!start) errors.startTime = 'Choose a start date and time.'
  else if (start <= new Date()) errors.startTime = 'The start time must be in the future.'
  if (!end) errors.endTime = 'Choose an end date and time.'
  else if (start && end <= start) errors.endTime = 'The end time must be after the start time.'
  if (deadline && start && deadline > start) errors.deadline = 'The registration deadline cannot be after the event starts.'
  return errors
}

function toForm(event) {
  return {
    title: event.title,
    description: event.description ?? '',
    location: event.location,
    categoryId: String(event.categoryId),
    startTime: toInputValue(event.startTimeUtc),
    endTime: toInputValue(event.endTimeUtc),
    deadline: toInputValue(event.registrationDeadlineUtc),
    capacity: String(event.capacity),
    waitlistEnabled: event.waitlistEnabled,
  }
}

function Form({ eventId, initial, bookedSeats, categories }) {
  const navigate = useNavigate()
  const toast = useToast()
  const isEdit = Boolean(eventId)
  const [form, setForm] = useState(initial)
  const [errors, setErrors] = useState({})
  const [formError, setFormError] = useState('')
  const [saving, setSaving] = useState(false)

  const update = (field) => (event) => {
    const value = event.target.type === 'checkbox' ? event.target.checked : event.target.value
    setForm((current) => ({ ...current, [field]: value }))
    setErrors((current) => ({ ...current, [field]: undefined }))
  }

  const payload = () => ({
    title: form.title.trim(),
    description: form.description.trim(),
    location: form.location.trim(),
    categoryId: Number(form.categoryId),
    startTimeUtc: fromInputValue(form.startTime),
    endTimeUtc: fromInputValue(form.endTime),
    registrationDeadlineUtc: fromInputValue(form.deadline),
    capacity: Number(form.capacity),
    waitlistEnabled: form.waitlistEnabled,
  })

  const submit = async (publishAfter) => {
    setFormError('')
    const found = validate(form, bookedSeats)
    setErrors(found)
    if (Object.keys(found).length > 0) return

    setSaving(true)
    try {
      if (isEdit) {
        await manageEventService.update(eventId, payload())
        toast.success('Event updated.')
      } else {
        const created = await manageEventService.create(payload())
        if (publishAfter) {
          try {
            await manageEventService.publish(created.id)
            toast.success('Event created and published.')
          } catch (error) {
            toast.error(`Saved as a draft, but it could not be published: ${getErrorMessage(error)}`)
          }
        } else {
          toast.success('Draft saved. Publish it from My events when it is ready.')
        }
      }
      navigate('/organiser/events')
    } catch (error) {
      const fieldErrors = getFieldErrors(error)
      setErrors(fieldErrors)
      setFormError(Object.keys(fieldErrors).length > 0 ? 'Please fix the highlighted fields.' : getErrorMessage(error))
      setSaving(false)
    }
  }

  return (
    <form
      className="card form-card event-form"
      noValidate
      onSubmit={(event) => {
        event.preventDefault()
        submit(false)
      }}
    >
      {formError && <Alert tone="error">{formError}</Alert>}

      <TextField label="Title" value={form.title} onChange={update('title')} error={errors.title} maxLength={200} />
      <div className="form-row">
        <SelectField label="Category" value={form.categoryId} onChange={update('categoryId')} error={errors.categoryId}>
          <option value="">Choose a category</option>
          {categories.map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </SelectField>
        <TextField label="Location" value={form.location} onChange={update('location')} error={errors.location} maxLength={300} />
      </div>
      <TextAreaField label="Description" rows={5} value={form.description} onChange={update('description')} error={errors.description} hint="Optional. What will people do or learn?" />

      <div className="form-row">
        <TextField label="Starts" type="datetime-local" value={form.startTime} onChange={update('startTime')} error={errors.startTime} />
        <TextField label="Ends" type="datetime-local" value={form.endTime} onChange={update('endTime')} error={errors.endTime} />
      </div>
      <div className="form-row">
        <TextField
          label="Registration deadline"
          type="datetime-local"
          value={form.deadline}
          onChange={update('deadline')}
          error={errors.deadline}
          hint="Optional. Without one, booking stays open until the event starts."
        />
        <TextField
          label="Capacity"
          type="number"
          min="1"
          max="100000"
          value={form.capacity}
          onChange={update('capacity')}
          error={errors.capacity}
          hint={bookedSeats > 0 ? `${bookedSeats} seats are already booked.` : 'Number of seats available.'}
        />
      </div>
      <label className="check">
        <input type="checkbox" checked={form.waitlistEnabled} onChange={update('waitlistEnabled')} />
        Allow a waitlist when the event is full
      </label>
      <p className="muted small">Times are in your local time zone and stored in UTC.</p>

      <div className="form-actions">
        {isEdit ? (
          <Button type="submit" loading={saving}>
            Save changes
          </Button>
        ) : (
          <>
            <Button type="submit" variant="secondary" disabled={saving}>
              Save as draft
            </Button>
            <Button type="button" loading={saving} onClick={() => submit(true)}>
              Save and publish
            </Button>
          </>
        )}
        <Link to="/organiser/events" className="btn btn-ghost">
          Cancel
        </Link>
      </div>
    </form>
  )
}

export default function EventForm() {
  const { id } = useParams()
  const isEdit = Boolean(id)

  const categories = useApi(eventService.categories)
  const event = useApi(eventService.get, { id }, { enabled: isEdit })

  const loadError = categories.error || event.error
  const ready = categories.data && (!isEdit || event.data)
  const blocked = isEdit && event.data && (!event.data.canManage || ['Cancelled', 'Completed'].includes(event.data.status))

  return (
    <div className="page narrow">
      <Link to="/organiser/events" className="back-link">
        <ArrowLeft size={16} /> My events
      </Link>
      <div className="page-head">
        <h1 className="page-title">{isEdit ? 'Edit event' : 'Create event'}</h1>
        <p className="muted">{isEdit ? 'Update the details. Registered participants see the changes straight away.' : 'Start with a draft. Nobody sees it until you publish.'}</p>
      </div>

      {loadError && <Alert tone="error">{getErrorMessage(loadError, 'Could not load this page.')}</Alert>}
      {!loadError && !ready && <PageLoader label="Loading..." />}
      {blocked && <Alert tone="warning">{event.data.canManage ? `A ${event.data.status.toLowerCase()} event cannot be edited.` : 'You can only edit your own events.'}</Alert>}

      {ready && !blocked && (
        <Form
          key={isEdit ? event.data.id : 'new'}
          eventId={id}
          initial={isEdit ? toForm(event.data) : EMPTY}
          bookedSeats={isEdit ? event.data.confirmedCount : 0}
          categories={categories.data}
        />
      )}
    </div>
  )
}
