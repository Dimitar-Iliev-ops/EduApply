import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { GraduationCap } from 'lucide-react'
import { PageHeader } from '@/components/common/headers'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { Pagination } from '@/components/tables/data-table'
import { Button } from '@/components/ui/button'
import { campaignList, getClass } from '@/features/campaigns/contracts'
import { ownOutcomes } from './api'
import { type Outcome } from './contracts'
import { Calculation, useCandidateSubject } from './shared'
import { formatDate, formatNumber } from '@/lib/format'

function ResultCard({ outcome }: { outcome: Outcome }) {
  const campaigns = useQuery({ queryKey: ['catalog', 'all-campaigns'], queryFn: ({ signal }) => campaignList(signal) })
  const assigned = useQuery({ queryKey: ['catalog', 'class', outcome.result.classId], enabled: outcome.result.classId !== null,
    queryFn: ({ signal }) => getClass(outcome.result.classId!, signal), retry: false })
  const campaign = campaigns.data?.items.find(item => item.id === outcome.campaignId)
  const score = outcome.result.scores.find(item => item.classId === outcome.result.classId)
  return <article className="surface candidate-panel result-card"><div className="split"><span className="eyebrow">Заявление № {outcome.result.registrationNumber}</span><span className="badge badge-success">Публикуван резултат</span></div>
    <p className="muted">{campaign?.name ?? 'Кампания № ' + outcome.campaignId} · {campaign?.stages.find(item => item.id === outcome.stageId)?.name ?? 'Етап № ' + outcome.stageId}</p>
    <GraduationCap size={30} aria-hidden /><h2>{outcome.result.classId !== null ? 'Класирани сте!' : 'Няма разпределено място'}</h2>
    {outcome.result.classId !== null ? <><h3>{outcome.result.className}</h3><p>{assigned.data?.schoolName ?? 'Училището не е достъпно в текущия публичен каталог.'}</p>
      <p>Желание № {outcome.result.preferencePosition}{score ? ' · Бал ' + formatNumber(score.score) : ''}</p>
    </> : <p>{outcome.result.reason === 'NoEligiblePreferences' ? 'Нито едно от желанията не покрива условията за участие.' : 'Местата в избраните паралелки са заети от кандидати с по-висок приоритет.'}</p>}
    <p className="muted">Публикувано на {formatDate(outcome.publishedUtc)}</p>
    {outcome.result.scores.map(item => <details className="score-detail" key={item.classId}><summary>Бал за паралелка № {item.classId} · {formatNumber(item.score)}</summary><Calculation calculation={item.calculation} /></details>)}
    <Button asChild variant="outline"><Link to={'/candidate/applications/' + outcome.result.applicationId}>Преглед на заявлението</Link></Button>
  </article>
}
export function ResultsPage() {
  const subject = useCandidateSubject()
  const [page, setPage] = useState(1)
  const query = useQuery(ownOutcomes(subject, page))
  return <><PageHeader title="Моите резултати" description="Официално публикуваните резултати за Вашите заявления. Изпълнените, но непубликувани класирания не се показват." />
    {query.isError ? <ErrorState error={query.error} retry={() => void query.refetch()} /> : !query.data ? <SkeletonLoader /> : !query.data.items.length
      ? <EmptyState title="Все още няма публикувани резултати" description="След одобрение на заявлението и публикуване на класирането резултатът ще се появи тук." />
      : <div className="application-grid">{query.data.items.map(item => <ResultCard key={item.runId} outcome={item} />)}</div>}
    {query.data && <Pagination page={page} pageSize={query.data.pageSize} total={query.data.totalCount} onPage={setPage} />}
  </>
}
