/** A bar showing how full an event is, with a plain-words label. */
export default function SeatsMeter({ capacity, confirmedCount }) {
  const percent = capacity > 0 ? Math.min(100, Math.round((confirmedCount / capacity) * 100)) : 0
  const left = Math.max(0, capacity - confirmedCount)
  const tone = left === 0 ? 'full' : percent >= 80 ? 'low' : 'ok'

  return (
    <div className="seats">
      <div className="seats-bar" role="progressbar" aria-valuenow={percent} aria-valuemin={0} aria-valuemax={100} aria-label="Seats taken">
        <span className={`seats-fill seats-${tone}`} style={{ width: `${percent}%` }} />
      </div>
      <p className="seats-text">{left === 0 ? 'Fully booked' : `${left} of ${capacity} seats left`}</p>
    </div>
  )
}
