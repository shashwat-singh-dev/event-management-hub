import { CalendarCheck } from 'lucide-react'
import { Link } from 'react-router-dom'

export default function Brand({ to = '/', light = false }) {
  return (
    <Link to={to} className={`brand ${light ? 'brand-light' : ''}`}>
      <span className="brand-mark">
        <CalendarCheck size={20} aria-hidden="true" />
      </span>
      <span>EventHub</span>
    </Link>
  )
}
