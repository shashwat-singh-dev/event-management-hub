/** Horizontal bars for a short list of named numbers. Pure CSS, no chart library. */
export default function BarList({ items, valueLabel = (item) => item.value, empty = 'Nothing to show yet.' }) {
  const max = Math.max(1, ...items.map((item) => item.value))
  if (items.length === 0) return <p className="muted">{empty}</p>
  return (
    <ul className="bar-list">
      {items.map((item) => (
        <li key={item.key ?? item.name}>
          <div className="bar-label">
            <span>{item.name}</span>
            <strong>{valueLabel(item)}</strong>
          </div>
          <div className="bar-track" role="img" aria-label={`${item.name}: ${valueLabel(item)}`}>
            <span className="bar-fill" style={{ width: `${(item.value / max) * 100}%` }} />
          </div>
        </li>
      ))}
    </ul>
  )
}
