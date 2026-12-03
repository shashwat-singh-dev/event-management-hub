import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { CalendarSearch, Search } from 'lucide-react'
import EventCard from '../../components/EventCard'
import Alert from '../../components/ui/Alert'
import Button from '../../components/ui/Button'
import EmptyState from '../../components/ui/EmptyState'
import { SelectField, TextField } from '../../components/ui/FormFields'
import Pagination from '../../components/ui/Pagination'
import { PageLoader } from '../../components/ui/Spinner'
import { useApi } from '../../hooks/useApi'
import { getErrorMessage } from '../../services/apiClient'
import { eventService } from '../../services/eventService'
import { endOfDayUtc, startOfDayUtc } from '../../utils/dates'

const PAGE_SIZE = 9

export default function EventList() {
  // The filters live in the address bar, so a refresh or the back button keeps them.
  const [searchParams, setSearchParams] = useSearchParams()
  const search = searchParams.get('search') ?? ''
  const categoryId = searchParams.get('categoryId') ?? ''
  const from = searchParams.get('from') ?? ''
  const to = searchParams.get('to') ?? ''
  const onlyAvailable = searchParams.get('available') === '1'
  const page = Number(searchParams.get('page')) || 1

  const [searchText, setSearchText] = useState(search)

  const update = (changes) => {
    const next = new URLSearchParams(searchParams)
    for (const [key, value] of Object.entries(changes)) {
      if (value === '' || value === null || value === false) next.delete(key)
      else next.set(key, String(value))
    }
    if (!('page' in changes)) next.delete('page') // any filter change starts again from page 1
    setSearchParams(next)
  }

  const clear = () => {
    setSearchText('')
    setSearchParams(new URLSearchParams())
  }

  const events = useApi(eventService.list, {
    search,
    categoryId,
    fromUtc: startOfDayUtc(from),
    toUtc: endOfDayUtc(to),
    onlyAvailable,
    page,
    pageSize: PAGE_SIZE,
  })
  const categories = useApi(eventService.categories)

  const hasFilters = Boolean(search || categoryId || from || to || onlyAvailable)

  return (
    <div className="container section">
      <div className="page-head">
        <h1>Upcoming events</h1>
        <p className="muted">Find something to attend and book your seat.</p>
      </div>

      <form
        className="card filters"
        role="search"
        onSubmit={(event) => {
          event.preventDefault()
          update({ search: searchText.trim() })
        }}
      >
        <TextField label="Search" type="search" placeholder="Title, location or keyword" value={searchText} onChange={(event) => setSearchText(event.target.value)} />
        <SelectField label="Category" value={categoryId} onChange={(event) => update({ categoryId: event.target.value })}>
          <option value="">All categories</option>
          {(categories.data ?? []).map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </SelectField>
        <TextField label="From" type="date" value={from} onChange={(event) => update({ from: event.target.value })} />
        <TextField label="To" type="date" value={to} onChange={(event) => update({ to: event.target.value })} />
        <label className="check">
          <input type="checkbox" checked={onlyAvailable} onChange={(event) => update({ available: event.target.checked ? '1' : '' })} />
          Only events with seats left
        </label>
        <div className="filters-actions">
          <Button type="submit">
            <Search size={16} /> Search
          </Button>
          {hasFilters && (
            <Button variant="ghost" onClick={clear}>
              Clear filters
            </Button>
          )}
        </div>
      </form>

      {events.error && (
        <Alert tone="error">
          {getErrorMessage(events.error, 'Could not load events.')}{' '}
          <button type="button" className="link-button" onClick={events.reload}>
            Try again
          </button>
        </Alert>
      )}

      {events.loading && !events.data && <PageLoader label="Loading events..." />}

      {events.data && (
        <>
          <p className="results-count" aria-live="polite">
            {events.data.total} {events.data.total === 1 ? 'event' : 'events'} found
          </p>

          {events.data.items.length === 0 ? (
            <div className="card">
              <EmptyState
                icon={CalendarSearch}
                title="No events match"
                message={hasFilters ? 'Try different keywords or clear the filters.' : 'There are no upcoming events yet. Check back soon.'}
                action={hasFilters && <Button onClick={clear}>Clear filters</Button>}
              />
            </div>
          ) : (
            <div className={`grid grid-events ${events.loading ? 'is-refreshing' : ''}`}>
              {events.data.items.map((event) => (
                <EventCard key={event.id} event={event} />
              ))}
            </div>
          )}

          <Pagination page={events.data.page} pageSize={events.data.pageSize} total={events.data.total} onChange={(next) => update({ page: next })} />
        </>
      )}
    </div>
  )
}
