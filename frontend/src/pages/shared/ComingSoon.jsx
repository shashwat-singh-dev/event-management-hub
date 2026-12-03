import { Hammer } from 'lucide-react'
import EmptyState from '../../components/ui/EmptyState'

/** Temporary page for screens that are built in a later stage. It is replaced as each stage is delivered. */
export default function ComingSoon({ title, stage }) {
  return (
    <div className="page">
      <h1 className="page-title">{title}</h1>
      <div className="card">
        <EmptyState icon={Hammer} title="Coming in the next build stage" message={`This screen is delivered in stage ${stage} of the frontend.`} />
      </div>
    </div>
  )
}
