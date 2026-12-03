export function Spinner({ size = 20 }) {
  return <span className="spinner" style={{ width: size, height: size }} role="status" aria-label="Loading" />
}

/** Centered loading indicator for a whole page or panel. */
export function PageLoader({ label = 'Loading...' }) {
  return (
    <div className="page-loader">
      <Spinner size={32} />
      <p>{label}</p>
    </div>
  )
}
