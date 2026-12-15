import { useSyncExternalStore } from 'react'
import { session } from '@/features/auth/session'

export const useSession = () => useSyncExternalStore(session.subscribe, session.state)
