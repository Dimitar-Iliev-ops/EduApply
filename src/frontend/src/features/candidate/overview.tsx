import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { ArrowRight, FileText, GraduationCap, ListChecks } from 'lucide-react'
import { PageHeader, SectionHeader } from '@/components/common/headers'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { StatisticsCard, StatusBadge, ProgressIndicator } from '@/components/common/indicators'
import { Button } from '@/components/ui/button'
import { Pagination } from '@/components/tables/data-table'
import { campaignList, stageToStart } from '@/features/campaigns/contracts'
import { useSession } from '@/hooks/use-session'
import { formatDate } from '@/lib/format'
import { ownApplications, ownOutcomes, createApplication, ownApplication, ownHistory, ownReviews, ownValidation } from './api'
import { useCandidateSubject } from './shared'

function ApplicationInsights({ id }: { id: number }) {
  const subject = useCandidateSubject()
  const detail = useQuery(ownApplication(subject, id))
  const validation = useQuery(ownValidation(subject, id))
  const history = useQuery(ownHistory(subject, id))
  const reviews = useQuery(ownReviews(subject, id))
  const comment = reviews.data?.findLast(item => item.comment)
  const issues = validation.data?.issues ?? []
  const groups = [['account_information_required', 'birth_date_required', 'address_required'], ['previous_school_required'], ['required_result_missing', 'invalid_result'], ['required_document_missing', 'invalid_documents', 'document_unavailable'], ['preferences_required', 'class_unavailable', 'class_eligibility_not_met']]
  const complete = groups.filter(group => !issues.some(issue => group.includes(issue.code))).length
  return <section className="surface candidate-panel"><h2>Последно заявление</h2>
    {(detail.isError || validation.isError || history.isError || reviews.isError) && <ErrorState error={detail.error ?? validation.error ?? history.error ?? reviews.error} />}
    {detail.data && validation.data && <ProgressIndicator label={'Попълнени раздели: ' + complete + ' от 5'} value={complete} max={5} />}
    {comment && <aside className="notice"><strong>Коментар от комисията</strong><p>{comment.comment}</p></aside>}
    {history.data?.slice(-3).reverse().map((item, index) => <p key={index}><StatusBadge status={item.toStatus} /> <span className="muted">{formatDate(item.createdUtc)}</span></p>)}
    <Button asChild><Link to={'/candidate/applications/' + id}>{detail.data?.application.status === 'ReturnedForCorrection' ? 'Коригирайте заявлението' : detail.data?.application.status === 'Draft' ? 'Продължете заявлението' : 'Преглед на статуса'}</Link></Button>
  </section>
}
export function ApplicationsPage({ dashboard = false }: { dashboard?: boolean }) {
  const subject = useCandidateSubject()
  const account = useSession()
  const [page, setPage] = useState(1)
  const [params] = useSearchParams()
  const [selected, setSelected] = useState(params.get('campaign') ?? '')
  const navigate = useNavigate()
  const client = useQueryClient()
  const applications = useQuery(ownApplications(subject, page))
  const campaigns = useQuery({ queryKey: ['catalog', 'all-campaigns'], queryFn: ({ signal }) => campaignList(signal), refetchInterval: 30_000 })
  const outcomes = useQuery({ ...ownOutcomes(subject), enabled: dashboard })
  const create = useMutation({ mutationFn: () => {
    const campaign = campaigns.data?.items.find(item => String(item.id) === selected)
    const stage = campaign && stageToStart(campaign)
    if (!campaign || !stage) throw new Error('No available stage')
    return createApplication(campaign.id, stage.id)
  }, onSuccess: data => {
    const id = data.application.id
    client.setQueryData(ownApplication(subject, id).queryKey, data)
    void client.invalidateQueries({ predicate: query => query.queryKey[0] === 'private' && query.queryKey[1] === subject &&
      typeof query.queryKey[2] === 'string' && query.queryKey[2].startsWith('/applications/me?') })
    navigate('/candidate/applications/' + id + '/edit')
  } })
  const available = campaigns.data?.items.filter(item => stageToStart(item)) ?? []
  return <>
    <PageHeader title={dashboard ? 'Здравейте' + (account.kind === 'authenticated' ? ', ' + account.user.firstName : '') + '!' : 'Моите заявления'}
      description={dashboard ? 'Вашият следващ образователен етап започва тук.' : 'Проследявайте подадените заявления и продължете започнатите чернови.'}>
      <Button asChild variant="outline"><Link to="/candidate/profile">Моят профил</Link></Button>
    </PageHeader>
    {dashboard && applications.data && <div className="statistics-grid">
      <StatisticsCard icon={<FileText aria-hidden />} label="Мои заявления" value={applications.data.totalCount} />
      {outcomes.data && <StatisticsCard icon={<GraduationCap aria-hidden />} label="Публикувани мои резултати" value={outcomes.data.totalCount} />}
    </div>}
    {dashboard && applications.data?.items[0] && <ApplicationInsights id={applications.data.items[0].id} />}
    {dashboard && outcomes.data?.items[0] && <aside className="notice success"><strong>{outcomes.data.items[0].result.className ? 'Публикувано класиране: ' + outcomes.data.items[0].result.className : 'Имате публикуван резултат от класиране.'}</strong><p><Link className="text-link" to="/candidate/results">Вижте своя резултат</Link></p></aside>}
    <section className="surface candidate-panel">
      <SectionHeader title="Ново заявление" description="Едно заявление за всяка кампания. Подредете всички желания в него." />
      {campaigns.isError ? <ErrorState error={campaigns.error} retry={() => void campaigns.refetch()} /> : campaigns.isPending ? <SkeletonLoader />
        : available.length ? <form className="inline-form" onSubmit={event => { event.preventDefault(); create.mutate() }}>
          <div className="field"><label htmlFor="new-campaign">Кампания</label><select id="new-campaign" className="control" required value={selected} onChange={event => setSelected(event.target.value)}><option value="">Изберете кампания</option>{available.map(item => <option value={item.id} key={item.id}>{item.name}</option>)}</select></div>
          <Button type="submit" disabled={!selected || create.isPending}>{create.isPending ? 'Създаване…' : 'Създаване на заявление'}<ArrowRight size={17} aria-hidden /></Button>
        </form> : <EmptyState title="Няма кампании за ново заявление" description="Проверявайте обявените кампании за следващ прием." />}
      {create.isError && <ErrorState error={create.error} />}
    </section>
    <SectionHeader title={dashboard ? 'Продължете кандидатстването' : 'История на заявленията'} />
    {applications.isError ? <ErrorState error={applications.error} retry={() => void applications.refetch()} /> : !applications.data ? <SkeletonLoader />
      : !applications.data.items.length ? <EmptyState title="Все още нямате заявление" description="Попълнете профила си и изберете кампания, за да започнете." />
        : <div className="application-grid">{applications.data.items.map(item => {
          const campaign = campaigns.data?.items.find(value => value.id === item.campaignId)
          const stage = campaign?.stages.find(value => value.id === item.stageId)
          return <article className="surface candidate-panel application-card" key={item.id}>
            <div className="split"><span className="eyebrow">Заявление № {item.registrationNumber}</span><StatusBadge status={item.status} /></div>
            <h2>{campaign?.name ?? 'Кампания № ' + item.campaignId}</h2><p className="muted">Създадено на {formatDate(item.createdUtc)}</p>
            {stage && <p>Краен срок: {formatDate(item.status === 'ReturnedForCorrection' ? stage.correctionDeadlineUtc : stage.applicationsCloseUtc)}</p>}
            <p>{item.status === 'Draft' ? 'Следваща стъпка: попълнете данните, документите и желанията.' : item.status === 'ReturnedForCorrection' ? 'Следваща стъпка: прочетете коментара на комисията и изпратете корекция.' : item.status === 'Approved' ? 'Заявлението е одобрено. Следете публикуваните резултати.' : 'Заявлението е подадено. Комисията ще извърши преглед.'}</p>
            <Button asChild variant="outline"><Link to={'/candidate/applications/' + item.id}>Преглед на заявлението<ArrowRight size={16} aria-hidden /></Link></Button>
          </article>
        })}</div>}
    {applications.data && <Pagination page={page} pageSize={applications.data.pageSize} total={applications.data.totalCount} onPage={setPage} />}
    {dashboard && <section className="surface candidate-panel next-steps"><ListChecks aria-hidden /><div><h2>Проверете резултатите от приема</h2><p className="muted">Виждате само публикуваните резултати за Вашите заявления.</p></div><Button asChild variant="outline"><Link to="/candidate/results">Моите резултати</Link></Button></section>}
  </>
}
