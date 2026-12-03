const dateTimeFormat = new Intl.DateTimeFormat(undefined, {
  weekday: 'short',
  day: 'numeric',
  month: 'short',
  year: 'numeric',
  hour: 'numeric',
  minute: '2-digit',
})

const dateFormat = new Intl.DateTimeFormat(undefined, {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
})

const timeFormat = new Intl.DateTimeFormat(undefined, { hour: 'numeric', minute: '2-digit' })

// The API sends UTC times ending in "Z". These helpers show them in the viewer's own time zone.
export function formatDateTime(value) {
  return value ? dateTimeFormat.format(new Date(value)) : '-'
}

export function formatDate(value) {
  return value ? dateFormat.format(new Date(value)) : '-'
}

export function formatTime(value) {
  return value ? timeFormat.format(new Date(value)) : '-'
}

/** ISO UTC string -> value for <input type="datetime-local"> in the viewer's time zone. */
export function toInputValue(value) {
  if (!value) return ''
  const date = new Date(value)
  const pad = (n) => String(n).padStart(2, '0')
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`
}

/** Value from <input type="datetime-local"> (viewer's time zone) -> ISO UTC string for the API. */
export function fromInputValue(value) {
  return value ? new Date(value).toISOString() : null
}
