/** A number with a label, used on dashboards. tone: brand | success | warning | danger. */
export default function StatCard({ label, value, hint, icon: Icon, tone = 'brand' }) {
  return (
    <div className="stat-card">
      {Icon && (
        <span className={`stat-icon stat-${tone}`}>
          <Icon size={22} aria-hidden="true" />
        </span>
      )}
      <div>
        <p className="stat-label">{label}</p>
        <p className="stat-value">{value}</p>
        {hint && <p className="stat-hint">{hint}</p>}
      </div>
    </div>
  )
}
