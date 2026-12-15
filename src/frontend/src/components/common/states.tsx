import { AlertCircle, Inbox } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { ApiError, errorMessage } from '@/services/gateway'

export function EmptyState({ title, description }: { title: string; description?: string }) {
  return <div className="state-panel"><Inbox aria-hidden /><h3>{title}</h3>{description && <p>{description}</p>}</div>
}
export function ErrorState({ error, retry }: { error: unknown; retry?: () => void }) {
  return <div className="state-panel" role="alert"><AlertCircle aria-hidden /><h3>Възникна проблем</h3><p>{errorMessage(error)}</p>
    {error instanceof ApiError && error.correlationId && <small>Код за справка {error.correlationId}</small>}
    {retry && <Button variant="outline" onClick={retry}>Опитайте отново</Button>}
  </div>
}
export function SkeletonLoader({ label = 'Зареждане…' }: { label?: string }) {
  return <div className="state-panel" role="status"><span>{label}</span><div className="skeleton" aria-hidden /><div className="skeleton short" aria-hidden /></div>
}
