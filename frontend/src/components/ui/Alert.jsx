import { CheckCircle2, Info, TriangleAlert, XCircle } from 'lucide-react'

const ICONS = { error: XCircle, warning: TriangleAlert, success: CheckCircle2, info: Info }

/** tone: error | warning | success | info. */
export default function Alert({ tone = 'info', title, children, className = '' }) {
  const Icon = ICONS[tone]
  return (
    <div className={`alert alert-${tone} ${className}`.trim()} role={tone === 'error' ? 'alert' : 'status'}>
      <Icon size={20} aria-hidden="true" />
      <div>
        {title && <strong>{title}</strong>}
        {children && <p>{children}</p>}
      </div>
    </div>
  )
}
