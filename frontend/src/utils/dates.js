/** "2026-12-05" (from a date input) -> ISO UTC string for the start of that day in the viewer's time zone. */
export function startOfDayUtc(dateString) {
  return dateString ? new Date(`${dateString}T00:00:00`).toISOString() : ''
}

/** "2026-12-05" -> ISO UTC string for the last second of that day in the viewer's time zone. */
export function endOfDayUtc(dateString) {
  return dateString ? new Date(`${dateString}T23:59:59`).toISOString() : ''
}

export function isFuture(isoString) {
  return new Date(isoString).getTime() > Date.now()
}
