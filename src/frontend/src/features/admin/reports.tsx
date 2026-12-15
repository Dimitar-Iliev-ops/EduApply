import { useQuery } from '@tanstack/react-query'
import { Link, useLocation, useParams, useSearchParams } from 'react-router'
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { z } from 'zod'
import { PageHeader, SectionHeader } from '@/components/common/headers'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { StatusBadge, StatisticsCard } from '@/components/common/indicators'
import { DataTable, Pagination } from '@/components/tables/data-table'
import { Button } from '@/components/ui/button'
import { formatDate } from '@/lib/format'
import { pageOf } from '@/services/gateway'
import { categoryLabels, preferenceSchema } from '@/features/candidate/contracts'
import { useAdminQuery, useLookup } from './api'
import { ReferenceInput } from './configuration'
import { reference } from './resources'
import { Occupancy, runSchema, statsSchema } from './ranking'

export const totals = z.object({
  candidates: z.number(), applications: z.number(), approved: z.number(), pending: z.number(), returned: z.number(),
  drafts: z.number(), activeCampaigns: z.number(), availablePlaces: z.number(),
  submissions: z.array(z.object({ date: z.iso.date(), count: z.number() })),
  campaigns: z.array(z.object({ id: z.number(), stageCount: z.number(), applicationCount: z.number() })),
})
const audit = z.object({
  id: z.number(), actorId: z.string(), operation: z.string(), resourceType: z.string(), resourceId: z.string(),
  createdUtc: z.string(), fieldsProvided: z.array(z.string()),
})
const application = z.object({
  id: z.number(), registrationNumber: z.number(), campaignId: z.number(), campaignName: z.string(),
  stageId: z.number(), stageName: z.string(), candidateName: z.string().nullable(), status: z.string(),
  submittedUtc: z.string().nullable(), submissionRevision: z.number(),
})
const detail = z.object({ application, preferences: z.array(preferenceSchema),
  documentCategories: z.array(z.string()), history: z.array(z.object({ status: z.string(), actorId: z.string(), createdUtc: z.string() })) })
const operationNames: Record<string, string> = {
  Create: 'Създаване', Update: 'Редактиране', Activate: 'Активиране', Archive: 'Архивиране',
  StartReview: 'Начало на преглед', Approve: 'Одобряване', ReturnForCorrection: 'Връщане за корекция',
  CreateVersion: 'Нова версия', SetStatus: 'Промяна на активност',
  CandidateWrite: 'Запис от кандидат', RankingSnapshotCreatedOrReplayed: 'Входна снимка за класиране',
}

export function AdministratorDashboard() {
  const overview = useQuery(useAdminQuery('/admin/reports/dashboard', totals))
  const auditLog = useQuery(useAdminQuery('/admin/reports/audit?pageSize=6&administrativeOnly=true', pageOf(audit)))
  const recent = useQuery(useAdminQuery('/rankings?pageSize=1', pageOf(runSchema)))
  const published = useQuery(useAdminQuery('/rankings?pageSize=1&status=Published', pageOf(runSchema)))
  const last = recent.data?.items[0]
  const publishedRun = published.data?.items[0]
  const occupancyRun = last && ['Completed', 'Published'].includes(last.status) ? last : publishedRun
  const statistics = useQuery(useAdminQuery('/rankings/' + occupancyRun?.id + '/statistics', statsSchema, !!occupancyRun))
  const data = overview.data
  const trend = data?.submissions.map(item => ({ date: item.date.slice(8) + '.' + item.date.slice(5, 7), count: item.count })) ?? []
  const statuses = data ? [{ name: 'Чернови', count: data.drafts }, { name: 'Чакащи', count: data.pending }, { name: 'Одобрени', count: data.approved }, { name: 'Върнати', count: data.returned }] : []
  return <>
    <PageHeader title="Административно табло" description="Прием, натоварване и актуално състояние на класирането.">
      <Button asChild><Link to="/admin/campaigns/new">Нова кампания</Link></Button>
    </PageHeader>
    {overview.isError ? <ErrorState error={overview.error} retry={() => void overview.refetch()} /> : !data ? <SkeletonLoader /> : <>
      <div className="stats-grid commission-statistics">{([
        ['Кандидатски профили', data.candidates], ['Заявления', data.applications], ['Одобрени', data.approved], ['Чакащи преглед', data.pending],
        ['Върнати за корекция', data.returned], ['Активни кампании', data.activeCampaigns], ['Обявени места', data.availablePlaces],
      ] as const).map(([label, value]) => <StatisticsCard key={label} label={label} value={value} />)}</div>
      <div className="commission-dashboard-grid">
        <section className="surface candidate-panel"><SectionHeader title="Нови заявления" description="Първоначални подавания през последните 30 дни по UTC." />
          {trend.length ? <MetricChart data={trend.map(item => ({ name: item.date, count: item.count }))} /> : <EmptyState title="Няма подавания за периода" />}
        </section>
        <section className="surface candidate-panel"><SectionHeader title="Състояние на заявленията" />
          {data.applications ? <MetricChart data={statuses} /> : <EmptyState title="Все още няма заявления" />}
        </section>
      </div>
    </>}
    <div className="commission-dashboard-grid">
      <section className="surface candidate-panel"><SectionHeader title="Класиране и публикация" />
        {recent.isError ? <ErrorState error={recent.error} /> : last ? <p><Link to={'/admin/rankings/' + last.id}>Последно изпълнение · v{last.version}</Link> <StatusBadge status={last.status} /></p> :
          recent.isPending ? <SkeletonLoader /> : <p className="muted">Няма изпълнения.</p>}
        {published.isError ? <ErrorState error={published.error} /> : published.isPending ? <SkeletonLoader /> : <p>{publishedRun?.publishedUtc ?
          <Link to={'/admin/rankings/' + publishedRun.id}>Последна публикация · {formatDate(publishedRun.publishedUtc)}</Link> : 'Няма публикувани класирания.'}</p>}
      </section>
      <section className="surface candidate-panel"><SectionHeader title="Последни административни действия"><Link to="/admin/audit">Към журнала</Link></SectionHeader>
        {auditLog.isError ? <ErrorState error={auditLog.error} /> : !auditLog.data ? <SkeletonLoader /> : auditLog.data.items.length ?
          <ol className="commission-events">{auditLog.data.items.map(row => <li key={row.id}><strong>{operationNames[row.operation] ?? row.operation}</strong>
            <small>{row.resourceType} № {row.resourceId} · {formatDate(row.createdUtc)}</small></li>)}</ol> : <EmptyState title="Няма действия" />}
      </section>
    </div>
    {occupancyRun && <section className="surface candidate-panel"><SectionHeader title="Заетост на паралелките">
      <Link to={'/admin/rankings/' + occupancyRun.id}>Класиране v{occupancyRun.version}</Link></SectionHeader>
      {statistics.isError ? <ErrorState error={statistics.error} /> : !statistics.data ? <SkeletonLoader /> : <Occupancy classes={statistics.data.classes} />}
    </section>}
  </>
}

function MetricChart({ data }: { data: { name: string; count: number }[] }) {
  return <div className="admin-chart" role="img" aria-label={data.map(item => item.name + ': ' + item.count).join(', ')}>
    <ResponsiveContainer width="100%" height={220}><BarChart data={data} margin={{ left: -20, right: 12 }}>
      <CartesianGrid strokeDasharray="3 3" /><XAxis dataKey="name" /><YAxis allowDecimals={false} /><Tooltip />
      <Bar name="Заявления" dataKey="count" fill="#22755f" radius={[4, 4, 0, 0]} />
    </BarChart></ResponsiveContainer>
  </div>
}

export function ReportList({ log = false }: { log?: boolean }) {
  const [params, setParams] = useSearchParams()
  const stages = useQuery(useLookup('stages'))
  const page = Math.max(1, Number(params.get('page')) || 1)
  const filter = new URLSearchParams({ ...Object.fromEntries(params), page: String(page), pageSize: '15' })
  const results = useQuery(useAdminQuery('/admin/reports/applications?' + filter, pageOf(application), !log))
  const journal = useQuery(useAdminQuery('/admin/reports/audit?' + filter, pageOf(audit), log))
  const query = log ? journal : results
  const change = (values: Record<string, string>) => {
    const next = new URLSearchParams(params)
    if (!('page' in values)) next.delete('page')
    for (const [key, value] of Object.entries(values)) if (value) next.set(key, value); else next.delete(key)
    setParams(next)
  }
  return <>
    <PageHeader title={log ? 'Одитен журнал' : 'Заявления'} description={log ? 'Административни и оперативни събития в услугата за прием.' : 'Статус и метаданни на заявленията за прием.'} />
    <section className="surface candidate-panel form-grid">
      <form className="commission-search" key={params.get('search') ?? ''} onSubmit={event => {
        event.preventDefault()
        change({ search: String(new FormData(event.currentTarget).get('search') ?? '') })
      }}><label className="field">{log ? 'Актьор, ресурс или действие' : 'Кандидат или регистрационен номер'}<input name="search" type="search" className="control" maxLength={150} defaultValue={params.get('search') ?? ''} /></label>
        <Button type="submit" variant="outline">Търси</Button>
      </form>
      {log ? <label className="field">Действие<select className="control" value={params.get('operation') ?? ''} onChange={event => change({ operation: event.target.value })}>
        <option value="">Всички</option>{Object.entries(operationNames).map(([value, label]) => <option value={value} key={value}>{label}</option>)}
      </select></label> : <>
        <ReferenceInput field={reference('campaignId', 'Кампания', 'campaigns', true)} value={params.get('campaignId') ?? ''} change={value => change({ campaignId: value, stageId: '' })} />
        <label className="field">Етап<select className="control" value={params.get('stageId') ?? ''} onChange={event => change({ stageId: event.target.value })}><option value="">Всички етапи</option>
          {stages.data?.filter(item => !params.get('campaignId') || String(item.campaignId) === params.get('campaignId')).map(item => <option value={item.id} key={item.id}>{item.name}</option>)}
        </select></label>
        <label className="field">Статус<select className="control" value={params.get('status') ?? ''} onChange={event => change({ status: event.target.value })}>
          <option value="">Всички</option><option value="Draft">Чернова</option><option value="Submitted">Подадено</option>
          <option value="UnderReview">В преглед</option><option value="Approved">Одобрено</option><option value="ReturnedForCorrection">За корекция</option>
        </select></label>
      </>}
      <label className="field">Подредба<select className="control" value={params.get('descending') ?? 'true'} onChange={event => change({ descending: event.target.value })}>
        <option value="true">Низходяща</option><option value="false">Възходяща</option></select></label>
      <Button variant="quiet" onClick={() => setParams({})}>Изчисти</Button>
    </section>
    {query.isError ? <ErrorState error={query.error} retry={() => void query.refetch()} /> : !query.data ? <SkeletonLoader /> : <>
      {!query.data.items.length && <EmptyState title="Няма записи по тези филтри" />}
      {log && !!journal.data?.items.length && <DataTable label="Одитен журнал" rows={journal.data.items} rowId={row => row.id} columns={[
        { id: 'time', title: 'Дата', render: row => formatDate(row.createdUtc) },
        { id: 'actor', title: 'Актьор', render: row => <small className="admin-id">{row.actorId}</small> },
        { id: 'operation', title: 'Действие', render: row => operationNames[row.operation] ?? row.operation },
        { id: 'resource', title: 'Ресурс', render: row => row.resourceType + ' № ' + row.resourceId },
        { id: 'fields', title: 'Подадени полета', render: row => row.fieldsProvided.join(', ') || '—' },
      ]} />}
      {!log && !!results.data?.items.length && <DataTable label="Заявления" rows={results.data.items} rowId={row => row.id} columns={[
        { id: 'number', title: 'Рег. №', render: row => <Link to={'/admin/applications/' + row.id} state={{ filters: params.toString() }}>{row.registrationNumber}</Link> },
        { id: 'candidate', title: 'Кандидат', render: row => row.candidateName ?? '—' },
        { id: 'campaign', title: 'Кампания', render: row => row.campaignName },
        { id: 'stage', title: 'Етап', render: row => row.stageName },
        { id: 'date', title: 'Подадено', render: row => row.submittedUtc ? formatDate(row.submittedUtc) : '—' },
        { id: 'status', title: 'Статус', render: row => <StatusBadge status={row.status} /> },
      ]} />}
      <Pagination page={page} pageSize={query.data.pageSize} total={query.data.totalCount} onPage={value => change({ page: String(value) })} />
    </>}
  </>
}

export function AdminApplication() {
  const id = Number(useParams().id)
  const previous = useLocation().state?.filters
  const back = '/admin/applications' + (typeof previous === 'string' ? '?' + previous : '')
  const valid = Number.isInteger(id) && id > 0
  const query = useQuery(useAdminQuery('/admin/reports/applications/' + id, detail, valid))
  const app = query.data?.application
  const published = useQuery(useAdminQuery('/rankings?status=Published&pageSize=1&campaignId=' + app?.campaignId + '&stageId=' + app?.stageId, pageOf(runSchema), !!app))
  const run = published.data?.items[0]
  const outcome = useQuery(useAdminQuery('/rankings/' + run?.id + '/results?registrationNumber=' + app?.registrationNumber + '&pageSize=1',
    pageOf(z.object({ className: z.string().nullable(), preferencePosition: z.number().nullable() })), !!run && !!app))
  if (!valid) return <EmptyState title="Невалидно заявление" />
  if (query.isError) return <ErrorState error={query.error} />
  if (!query.data || !app) return <SkeletonLoader />
  const result = outcome.data?.items[0]
  return <>
    <PageHeader title={'Заявление № ' + app.registrationNumber} description={app.campaignName + ' · ' + app.stageName}><div className="actions"><StatusBadge status={app.status} /><Button asChild variant="outline"><Link to={back}>Към заявленията</Link></Button></div></PageHeader>
    <div className="admin-workspace">
      <section className="surface candidate-panel"><SectionHeader title={app.candidateName ?? 'Заявление без подадена версия'} />
        {app.submittedUtc && <p>Подадена версия {app.submissionRevision} · {formatDate(app.submittedUtc)}</p>}
        <h3>Подадени желания</h3><ol>{query.data.preferences.map(item => <li key={item.classId}>{item.position}. {item.className} · {item.classCode}</li>)}</ol>
        <h3>Документи</h3><ul>{query.data.documentCategories.map((key, index) => <li key={key + index}>{categoryLabels[key as keyof typeof categoryLabels] ?? key}</li>)}</ul>
        <p className="muted">Съдържанието на документите е достъпно при преглед от комисията.</p>
        <h3>Публикувано класиране</h3>
        {published.isError || outcome.isError ? <ErrorState error={published.error ?? outcome.error} /> :
          result ? <p>{result.className ?? 'Без разпределено място'}{result.preferencePosition && ' · желание № ' + result.preferencePosition}</p> :
          <p>Няма публикуван резултат за заявлението.</p>}
        {run && <Link to={'/admin/rankings/' + run.id + '?registrationNumber=' + app.registrationNumber}>Преглед на класирането</Link>}
      </section>
      <section className="surface candidate-panel"><SectionHeader title="Хронология" />
        <ol className="commission-events">{query.data.history.map((item, index) => <li key={index}><StatusBadge status={item.status} />
          <small>{formatDate(item.createdUtc)} · {item.actorId}</small></li>)}</ol>
      </section>
    </div>
  </>
}
