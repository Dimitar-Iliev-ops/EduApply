import { Route, Routes, Link, useLocation } from 'react-router'
import { lazy, Suspense } from 'react'
import { AuthLayout, PublicLayout } from '@/layouts/public-layout'
import { AppShell } from '@/layouts/app-shell'
import { ProtectedRoute } from './protected-route'
import { HomePage } from '@/pages/home-page'
import { Button } from '@/components/ui/button'
import { SkeletonLoader } from '@/components/common/states'

const AuthPage = lazy(() => import('@/features/auth/auth-page').then(module => ({ default: module.AuthPage })))
const CampaignDetail = lazy(() => import('@/features/campaigns/catalog').then(module => ({ default: module.CampaignDetail })))
const CampaignsPage = lazy(() => import('@/features/campaigns/catalog').then(module => ({ default: module.CampaignsPage })))
const WorkspaceHome = lazy(() => import('@/pages/workspace-home').then(module => ({ default: module.WorkspaceHome })))
const RecoveryPage = lazy(() => import('@/features/auth/recovery-page').then(module => ({ default: module.RecoveryPage })))
const ProgramsPage = lazy(() => import('@/features/campaigns/programs-page').then(module => ({ default: module.ProgramsPage })))
const ApplicationsPage = lazy(() => import('@/features/candidate/overview').then(module => ({ default: module.ApplicationsPage })))
const ProfilePage = lazy(() => import('@/features/candidate/profile-page').then(module => ({ default: module.ProfilePage })))
const ApplicationPage = lazy(() => import('@/features/candidate/application-page').then(module => ({ default: module.ApplicationPage })))
const ResultsPage = lazy(() => import('@/features/candidate/results-page').then(module => ({ default: module.ResultsPage })))
const CommissionDashboard = lazy(() => import('@/features/commission/dashboard').then(module => ({ default: module.CommissionDashboard })))
const CommissionProfile = lazy(() => import('@/features/commission/dashboard').then(module => ({ default: module.CommissionProfile })))
const QueuePage = lazy(() => import('@/features/commission/queue').then(module => ({ default: module.QueuePage })))
const CommissionReview = lazy(() => import('@/features/commission/review').then(module => ({ default: module.CommissionReview })))
const Showcase = import.meta.env.DEV ? lazy(() => import('@/pages/design-preview')) : null
function RouteMessage({ denied = false }: { denied?: boolean }) {
  return <section className="container standalone"><h1>{denied ? 'Достъпът е ограничен' : 'Страницата не е намерена'}</h1>
    <p className="muted">{denied ? 'Вашата роля няма права за тази страница.' : 'Проверете адреса или се върнете към началната страница.'}</p>
    <Button asChild><Link to="/">Към началото</Link></Button>
  </section>
}
function CampaignDetailRoute() {
  const { pathname } = useLocation()
  return <CampaignDetail key={pathname} />
}
export function AppRoutes() {
  return <Suspense fallback={<main className="container standalone"><SkeletonLoader /></main>}><Routes>
    <Route element={<PublicLayout />}><Route index element={<HomePage />} />
      <Route path="campaigns" element={<CampaignsPage />} /><Route path="campaigns/:id" element={<CampaignDetailRoute />} />
      <Route path="programs" element={<ProgramsPage />} /><Route path="unauthorized" element={<RouteMessage denied />} /><Route path="forbidden" element={<RouteMessage denied />} /><Route path="*" element={<RouteMessage />} />
    </Route>
    <Route element={<AuthLayout />}><Route path="login" element={<AuthPage />} /><Route path="register" element={<AuthPage register />} /><Route path="forgot-password" element={<RecoveryPage />} /><Route path="reset-password" element={<RecoveryPage replace />} /></Route>
    {([['candidate', 'Candidate'], ['commission', 'CommissionMember'], ['admin', 'Administrator']] as const).map(([path, role]) =>
      <Route key={role} element={<ProtectedRoute role={role} />}>
        <Route path={path} element={<AppShell role={role} />}>
          <Route index element={role === 'Candidate' ? <ApplicationsPage dashboard /> : role === 'CommissionMember' ? <CommissionDashboard /> : <WorkspaceHome role={role} />} />
          {role === 'Candidate' && <><Route path="dashboard" element={<ApplicationsPage dashboard />} /><Route path="profile" element={<ProfilePage />} /><Route path="applications" element={<ApplicationsPage />} /><Route path="applications/:id" element={<ApplicationPage />} /><Route path="applications/:id/edit" element={<ApplicationPage edit />} /><Route path="results" element={<ResultsPage />} /></>}
          {role === 'CommissionMember' && <>
            <Route path="applications" element={<QueuePage />} />
            <Route path="applications/:id" element={<CommissionReview />} />
            <Route path="review" element={<QueuePage pending />} />
            <Route path="history" element={<CommissionDashboard history />} />
            <Route path="profile" element={<CommissionProfile />} />
          </>}
          <Route path="*" element={<RouteMessage />} />
        </Route>
      </Route>)}
    {Showcase && <Route path="/dev/components" element={<Suspense fallback={<SkeletonLoader />}><Showcase /></Suspense>} />}
  </Routes></Suspense>
}
