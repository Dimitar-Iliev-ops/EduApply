import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { PageHeader, SectionHeader } from '@/components/common/headers'
import { StatisticsCard, StatusBadge } from '@/components/common/indicators'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { formatDate } from '@/lib/format'
import { dashboardQuery, queueQuery, type ReviewActivity } from './api'
import { ScopeFields, scopeParams, useFilters } from './filters'
import { useReviewer } from './queue'

function Activity({ items, reviewer }: { items: ReviewActivity[]; reviewer: string }) {
  if (!items.length) return <EmptyState title="Няма скорошни прегледи" />
  return <ol className="commission-events">{items.map(item => <li key={item.reviewId}>
    <Link to={'/commission/applications/' + item.applicationId}>Заявление № {item.registrationNumber}</Link>
    <StatusBadge status={item.decision ?? 'UnderReview'} />
    <small>{formatDate(item.occurredUtc)} · {item.reviewerId === reviewer ? 'Вие' : item.reviewerId}</small>
  </li>)}</ol>
}

export function CommissionDashboard({ history = false }: { history?: boolean }) {
  const reviewer = useReviewer()
  const subject = reviewer?.id ?? ''
  const filters = useFilters()
  const scope = scopeParams(filters.params)
  const activityParams = new URLSearchParams(scope)
  activityParams.set('recentLimit', '20')
  const recent = new URLSearchParams(scope)
  recent.set('pageSize', '5')
  const stats = useQuery({ ...dashboardQuery(subject, activityParams), enabled: !!reviewer })
  const submissions = useQuery({ ...queueQuery(subject, recent), enabled: !!reviewer && !history })
  const counts = stats.data ? [
    { label: 'Очакват преглед', value: stats.data.pendingReviews, tone: 'pending' },
    { label: 'В преглед', value: stats.data.underReviewApplications, tone: 'active' },
    { label: 'Одобрени заявления', value: stats.data.approvedApplications, tone: 'approved' },
    { label: 'Върнати за корекция', value: stats.data.returnedApplications, tone: 'returned' },
  ] : []
  return <>
    <PageHeader title={history ? 'История на прегледите' : 'Табло на комисията'} description={history ? 'Последните 20 прегледа. Пълната хронология е в конкретното заявление.' : 'Проследявайте натоварването и отваряйте заявленията за преглед.'}>
      {!history && <Button asChild><Link to={'/commission/review?' + scope}>Към чакащите заявления</Link></Button>}
    </PageHeader>
    <section className="surface candidate-panel"><div className="form-grid"><ScopeFields {...filters} /></div></section>
    {stats.isError ? <ErrorState error={stats.error} retry={() => void stats.refetch()} /> : !stats.data ? <SkeletonLoader /> : <>
      {!history && <>
        <div className="stats-grid commission-statistics"><StatisticsCard label="Подадени заявления" value={stats.data.totalSubmittedApplications} />
          {counts.map(item => <StatisticsCard key={item.tone} label={item.label} value={item.value} />)}
        </div>
        {!!stats.data.totalSubmittedApplications && <section className="surface candidate-panel">
          <h2>Разпределение по статус</h2>
          <div className="commission-chart" role="img" aria-label={counts.map(item => item.label + ': ' + item.value).join(', ')}>
            {counts.filter(item => item.value).map(item => <span key={item.tone} className={item.tone} style={{ flexGrow: item.value }} />)}
          </div>
          <ul className="commission-legend">{counts.map(item => <li key={item.tone}><span className={item.tone} />{item.label}: {item.value}</li>)}</ul>
        </section>}
      </>}
      <div className={history ? '' : 'commission-dashboard-grid'}>
        {!history && <section className="surface candidate-panel"><SectionHeader title="Последно подадени" />
          {submissions.isError ? <ErrorState error={submissions.error} retry={() => void submissions.refetch()} /> : !submissions.data ? <SkeletonLoader /> :
            submissions.data.items.length ? <ol className="commission-events">{submissions.data.items.map(item => <li key={item.id}>
              <Link to={'/commission/applications/' + item.id}>№ {item.registrationNumber} · {item.candidateName}</Link>
              <StatusBadge status={item.status} /><small>{item.submittedUtc && formatDate(item.submittedUtc)}</small>
            </li>)}</ol> : <EmptyState title="Няма подадени заявления" />}
        </section>}
        <section className="surface candidate-panel"><SectionHeader title="Дейност по прегледите" /><Activity items={stats.data.recentReviewActivity} reviewer={subject} /></section>
      </div>
    </>}
  </>
}

export function CommissionProfile() {
  const user = useReviewer()
  return <><PageHeader title="Профил" /><section className="surface candidate-panel">
    <dl className="profile-identity"><div><dt>Име</dt><dd>{user?.firstName} {user?.lastName}</dd></div><div><dt>Имейл</dt><dd>{user?.email}</dd></div><div><dt>Роля</dt><dd>Член на комисия</dd></div></dl>
    <Button asChild variant="outline"><Link to="/forgot-password">Възстановяване на парола</Link></Button>
  </section></>
}
