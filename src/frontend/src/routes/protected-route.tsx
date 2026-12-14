import { Navigate, Outlet, useLocation } from 'react-router'
import { ErrorState, SkeletonLoader } from '@/components/common/states'
import { useSession } from '@/hooks/use-session'
import { session } from '@/features/auth/session'
import type { Role } from '@/features/auth/contracts'

export function ProtectedRoute({ role }: { role: Role }) {
  const state = useSession()
  const location = useLocation()
  if (state.kind === 'loading') return <main className="container standalone"><SkeletonLoader label="Проверка на сесията…" /></main>
  if (state.kind === 'unavailable') return <main className="container standalone"><ErrorState error={state.error} retry={session.retry} /></main>
  if (state.kind !== 'authenticated') return <Navigate to="/login" state={{ from: location.pathname + location.search }} replace />
  if (!state.user.roles.includes(role)) return <Navigate to="/forbidden" replace />
  return <Outlet />
}
