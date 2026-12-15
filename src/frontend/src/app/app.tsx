import { useEffect, useState } from 'react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { BrowserRouter, useLocation } from 'react-router'
import { Toaster } from 'sonner'
import { AppRoutes } from '@/routes/app-routes'
import { session } from '@/features/auth/session'

function RouteFocus() {
  const { pathname } = useLocation()
  useEffect(() => {
    window.scrollTo(0, 0)
    document.getElementById('main')?.focus({ preventScroll: true })
  }, [pathname])
  return null
}
export function App() {
  const [query] = useState(() => new QueryClient({ defaultOptions: { queries: { retry: false, staleTime: 30_000 }, mutations: { retry: false, gcTime: 0 } } }))
  useEffect(() => {
    const unsubscribe = session.subscribe(() => {
      const current = session.state()
      if (current.kind !== 'authenticated') query.removeQueries({ queryKey: ['private'] })
    })
    session.bootstrap()
    return unsubscribe
  }, [query])
  return <QueryClientProvider client={query}><BrowserRouter><RouteFocus /><AppRoutes /><Toaster position="bottom-right" closeButton richColors /></BrowserRouter></QueryClientProvider>
}
