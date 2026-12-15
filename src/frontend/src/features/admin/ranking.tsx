import { useEffect, useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router'
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { z } from 'zod'
import { Button } from '@/components/ui/button'
import { ConfirmationDialog } from '@/components/ui/confirmation-dialog'
import { PageHeader, SectionHeader } from '@/components/common/headers'
import { StatusBadge, StatisticsCard } from '@/components/common/indicators'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { DataTable, Pagination } from '@/components/tables/data-table'
import { Calculation } from '@/features/candidate/shared'
import { pageOf } from '@/services/gateway'
import { formatDate, formatNumber } from '@/lib/format'
import { nameOf, useAdminQuery, useAdminWrite, useLookup, writeAdmin, type Entity } from './api'
import { fullCalculation } from './formula'

export const runSchema = z.object({
  id: z.guid(), campaignId: z.number(), stageId: z.number(), version: z.number(), status: z.string(),
  administratorId: z.string(), createdUtc: z.string(), completedUtc: z.string().nullable(),
  publishedUtc: z.string().nullable(), failureCode: z.string().nullable(), rowVersion: z.string(),
})
export const classStat = z.object({ classId: z.number(), name: z.string(), availableCapacity: z.number(), assignedCount: z.number(), remainingPlaces: z.number() })
export const statsSchema = z.object({
  eligibleCandidateCount: z.number(), availablePlaces: z.number(), assignedCount: z.number(), unassignedCount: z.number(),
  classes: z.array(classStat), preferenceDistribution: z.array(z.object({ preferencePosition: z.number().nullable(), count: z.number() })),
})
const validation = z.object({ isReady: z.boolean(), sourceHash: z.string().nullable(), eligibleCandidateCount: z.number(), availablePlaces: z.number(), eligiblePreferenceCount: z.number(), issues: z.array(z.string()) })
const detail = z.object({
  run: runSchema, sourceHash: z.string().nullable(),
  preservedInput: z.object({ publicationNotBeforeUtc: z.string(), tiePolicy: z.object({ version: z.string(), missingOptional: z.string() }).passthrough(),
    candidates: z.array(z.object({ applicationId: z.number(), results: z.array(z.object({ subjectId: z.number(), score: z.number() })) })),
  }).nullable(),
  executionLog: z.array(z.object({ createdUtc: z.string(), event: z.string(), actorId: z.string() })),
})
const results = pageOf(z.object({
  applicationId: z.number(), registrationNumber: z.number(), classId: z.number().nullable(),
  className: z.string().nullable(), preferencePosition: z.number().nullable(), reason: z.string(),
  scores: z.array(z.object({ classId: z.number(), preferencePosition: z.number(), score: z.number(), mathematics: z.number().nullable(),
    bulgarian: z.number().nullable(), grade: z.number().nullable(), calculation: fullCalculation })),
}))
const policy = 'Общ бал → математика → български език → оценка за паралелката → по-ранен регистрационен номер. Липсващ незадължителен резултат е след наличния.'

function Select({ label, value, set, rows, empty = 'Изберете' }: { label: string; value: string; set: (value: string) => void; rows: Entity[]; empty?: string }) {
  return <label className="field">{label}<select className="control" value={value} onChange={event => set(event.target.value)}>
    <option value="">{empty}</option>{rows.map(row => <option value={row.id} key={row.id}>{row.name}</option>)}
  </select></label>
}

export function RankingSetup() {
  const navigate = useNavigate()
  const [campaign, setCampaign] = useState('')
  const [stage, setStage] = useState('')
  const [math, setMath] = useState('')
  const [bulgarian, setBulgarian] = useState('')
  const [grades, setGrades] = useState<Record<number, string>>({})
  const [intent, setIntent] = useState<{ signature: string; id: string }>()
  const campaigns = useQuery(useLookup('campaigns'))
  const stages = useQuery(useLookup('stages'))
  const classes = useQuery(useLookup('classes'))
  const subjects = useQuery(useLookup('subjects'))
  const currentStages = stages.data?.filter(item => String(item.campaignId) === campaign) ?? []
  const currentClasses = classes.data?.filter(item => String(item.campaignId) === campaign && item.isActive === true) ?? []
  const active = subjects.data?.filter(item => item.isActive) ?? []
  const exams = active.filter(item => item.resultType === 'ExamScore')
  const gradeSubjects = active.filter(item => item.resultType === 'Grade')
  const chosenStage = currentStages.find(item => String(item.id) === stage)
  const configuration = { campaignId: Number(campaign), stageId: Number(stage), tieBreak: {
    mathematicsSubjectId: Number(math), bulgarianSubjectId: Number(bulgarian),
    gradeSubjects: currentClasses.map(item => ({ classId: item.id, subjectId: Number(grades[item.id]) })),
  }}
  const signature = JSON.stringify(configuration)
  const check = useMutation({ mutationFn: async (request: typeof configuration & { requestId: string }) =>
    ({ signature: JSON.stringify({ campaignId: request.campaignId, stageId: request.stageId, tieBreak: request.tieBreak }),
      data: await writeAdmin('/rankings/validate', 'POST', request, validation) }) })
  const execute = useAdminWrite((request: typeof configuration & { requestId: string }) =>
    writeAdmin('/rankings/execute', 'POST', request, runSchema), 'Изпълнението е записано.', run => navigate('/admin/rankings/' + run.id))
  const ready = check.data?.signature === signature ? check.data.data : undefined
  const canCheck = !!(campaign && stage && math && bulgarian && math !== bulgarian && chosenStage?.sequence === 1 &&
    currentClasses.length && currentClasses.every(item => Number(grades[item.id]) > 0))
  const queries = [campaigns, stages, classes, subjects]
  return <>
    <PageHeader title="Класиране" description="Проверете входните данни, изпълнете класирането и прегледайте резултатите преди публикуване.">
      <Button asChild variant="outline"><Link to="/admin/rankings/history">История на класиранията</Link></Button>
    </PageHeader>
    {queries.some(query => query.isPending) && <SkeletonLoader />}
    {queries.map((query, index) => query.isError && <ErrorState key={index} error={query.error} retry={() => void query.refetch()} />)}
    <div className="admin-workspace">
      <section className="surface candidate-panel">
        <SectionHeader title="Кампания и критерии" />
        <fieldset disabled={check.isPending || execute.isPending}>
          <div className="form-grid">
            <Select label="Кампания" value={campaign} set={value => { setCampaign(value); setStage(''); setGrades({}) }} rows={campaigns.data?.filter(item => item.status === 'Active') ?? []} />
            <Select label="Етап" value={stage} set={setStage} rows={currentStages} />
            <Select label="Математика" value={math} set={setMath} rows={exams} />
            <Select label="Български език" value={bulgarian} set={setBulgarian} rows={exams} />
          </div>
          {campaign && <><h3>Оценка за всяка паралелка</h3><div className="form-grid">{currentClasses.map(item =>
            <Select key={item.id} label={item.name} value={grades[item.id] ?? ''} rows={gradeSubjects} set={value => setGrades(current => ({ ...current, [item.id]: value }))} />)}</div></>}
        </fieldset>
        <p className="notice">Правило за първи етап. След публикуване класирането за кампанията остава окончателно.</p>
        <p>{policy}</p>
      </section>
      <section className="surface candidate-panel">
        <SectionHeader title="Готовност за класиране" />
        <dl className="profile-identity">
          <div><dt>Паралелки</dt><dd>{currentClasses.length}</dd></div>
          <div><dt>Места</dt><dd>{ready?.isReady ? ready.availablePlaces : currentClasses.reduce((total, item) => total + Number(item.capacity ?? 0), 0)}</dd></div>
          <div><dt>Допустими кандидати</dt><dd>{ready?.isReady ? ready.eligibleCandidateCount : 'След проверка'}</dd></div>
        </dl>
        {typeof chosenStage?.rankingAvailableUtc === 'string' && <p>Класиране от {formatDate(chosenStage.rankingAvailableUtc)}</p>}
        {chosenStage && chosenStage.sequence !== 1 && <p role="status">Изберете първия етап.</p>}
        {!canCheck && <p className="muted">Изберете кампания, първи етап, два различни изпита и оценка за всяка паралелка.</p>}
        {check.data && !ready && <p className="notice warning">Настройките са променени. Проверете готовността отново.</p>}
        {ready && <><p role="status">{ready.isReady ? 'Входните данни са готови.' : 'Входните данни изискват проверка.'}</p>
          {!!ready.issues.length && <ul>{ready.issues.map(issue => <li key={issue}>{issue}</li>)}</ul>}</>}
        {check.isError && <ErrorState error={check.error} />}
        {execute.isError && <ErrorState error={execute.error} />}
        <div className="actions">
          <Button variant="outline" disabled={!canCheck || check.isPending || execute.isPending} onClick={() => {
            const id = intent?.signature === signature ? intent.id : crypto.randomUUID()
            setIntent({ signature, id })
            check.mutate({ ...configuration, requestId: id })
          }}>{check.isPending ? 'Проверка…' : 'Провери готовността'}</Button>
          <ConfirmationDialog trigger={<Button disabled={!ready?.isReady || check.isPending || execute.isPending || !intent}>{execute.isPending ? 'Изпълнение…' : 'Изпълни класиране'}</Button>}
            title="Изпълнение на класирането" description="Ще се запазят входните данни и резултатите от изпълнението. Публикуването се потвърждава отделно."
            confirm="Изпълни" onConfirm={() => { if (intent && ready?.isReady && !execute.isPending) execute.mutate({ ...configuration, requestId: intent.id }) }} />
        </div>
      </section>
    </div>
  </>
}

function RunCounts({ id, column }: { id: string; column: 'assignedCount' | 'unassignedCount' }) {
  const query = useQuery(useAdminQuery('/rankings/' + id + '/statistics', statsSchema))
  return <>{query.isError ? 'Недостъпно' : query.data?.[column] ?? '…'}</>
}

export function RankingHistory({ choose = false }: { choose?: boolean }) {
  const [page, setPage] = useState(1)
  const [status, setStatus] = useState('')
  const [campaign, setCampaign] = useState('')
  const [stage, setStage] = useState('')
  const campaigns = useQuery(useLookup('campaigns'))
  const stages = useQuery(useLookup('stages'))
  const params = new URLSearchParams({ page: String(page), pageSize: '10' })
  if (status) params.set('status', status)
  if (campaign) params.set('campaignId', campaign)
  if (stage) params.set('stageId', stage)
  const query = useQuery(useAdminQuery('/rankings?' + params, pageOf(runSchema)))
  return <>
    <PageHeader title={choose ? 'Резултати от класиране' : 'История на класиранията'}>
      <Button asChild><Link to="/admin/rankings">Ново класиране</Link></Button>
    </PageHeader>
    <div className="surface candidate-panel form-grid">
      <Select label="Кампания" value={campaign} set={value => { setCampaign(value); setStage(''); setPage(1) }} rows={campaigns.data ?? []} empty="Всички кампании" />
      <Select label="Етап" value={stage} set={value => { setStage(value); setPage(1) }} rows={stages.data?.filter(item => !campaign || String(item.campaignId) === campaign) ?? []} empty="Всички етапи" />
      <label className="field">Статус<select className="control" value={status} onChange={event => { setStatus(event.target.value); setPage(1) }}>
        <option value="">Всички</option><option value="Completed">Завършено</option><option value="Published">Публикувано</option><option value="Failed">Неуспешно</option>
      </select></label>
    </div>
    {query.isError ? <ErrorState error={query.error} retry={() => void query.refetch()} /> : !query.data ? <SkeletonLoader /> : <>
      {!query.data.items.length ? <EmptyState title="Няма класирания по тези филтри" /> : <DataTable label="Класирания" rows={query.data.items} rowId={row => row.id} columns={[
        { id: 'run', title: 'Изпълнение', render: row => <Link to={'/admin/rankings/' + row.id}>Версия {row.version}<br /><small className="admin-id">{row.id}</small></Link> },
        { id: 'scope', title: 'Кампания и етап', render: row => <>{nameOf(campaigns.data, row.campaignId)}<br />{nameOf(stages.data, row.stageId)}</> },
        { id: 'date', title: 'Дата', render: row => formatDate(row.completedUtc ?? row.createdUtc) },
        { id: 'administrator', title: 'Инициатор', render: row => <small className="admin-id">{row.administratorId}</small> },
        { id: 'assigned', title: 'Класирани', render: row => ['Completed', 'Published'].includes(row.status) ? <RunCounts id={row.id} column="assignedCount" /> : '—' },
        { id: 'unassigned', title: 'Некласирани', render: row => ['Completed', 'Published'].includes(row.status) ? <RunCounts id={row.id} column="unassignedCount" /> : '—' },
        { id: 'status', title: 'Състояние', render: row => <StatusBadge status={row.status} /> },
        { id: 'published', title: 'Публикация', render: row => row.publishedUtc ? formatDate(row.publishedUtc) : 'Непубликувано' },
      ]} />}
      <Pagination page={page} pageSize={query.data.pageSize} total={query.data.totalCount} onPage={setPage} />
    </>}
  </>
}

export function Occupancy({ classes, inspect }: { classes: z.infer<typeof classStat>[]; inspect?: (id: number) => void }) {
  if (!classes.length) return <EmptyState title="Няма паралелки в това класиране" />
  return <DataTable label="Заетост на паралелките" rows={classes} rowId={row => row.classId} columns={[
    { id: 'name', title: 'Паралелка', render: row => inspect ? <Button variant="quiet" onClick={() => inspect(row.classId)}>{row.name}</Button> : row.name },
    { id: 'capacity', title: 'Капацитет', render: row => row.availableCapacity },
    { id: 'assigned', title: 'Класирани', render: row => row.assignedCount },
    { id: 'remaining', title: 'Свободни', render: row => row.remainingPlaces },
    { id: 'occupancy', title: 'Заетост', render: row => row.remainingPlaces < 0 ? <strong role="alert">Превишен капацитет</strong> :
      <label className="progress-label">{row.availableCapacity ? Math.round(row.assignedCount * 100 / row.availableCapacity) : 0}%<progress max={Math.max(1, row.availableCapacity)} value={row.assignedCount} /></label> },
  ]} />
}

function RunResults({ id, run, info, statistics }: { id: string; run: z.infer<typeof runSchema>; info: z.infer<typeof detail>; statistics: z.infer<typeof statsSchema> }) {
  const [params, setParams] = useSearchParams()
  const [selected, setSelected] = useState<number>()
  const schools = useQuery(useLookup('schools'))
  const programs = useQuery(useLookup('programs'))
  const classes = useQuery(useLookup('classes'))
  const subjects = useQuery(useLookup('subjects'))
  const school = params.get('school') ?? ''
  const program = params.get('program') ?? ''
  const activeClasses = statistics.classes.filter(row => {
    const current = classes.data?.find(item => item.id === row.classId)
    return (!school || String(current?.schoolId) === school) && (!program || String(current?.programId) === program)
  })
  const args = new URLSearchParams({ pageSize: '15', page: params.get('page') ?? '1' })
  for (const key of ['classId', 'assigned', 'preferencePosition', 'registrationNumber']) {
    const value = params.get(key)
    if (value) args.set(key, value)
  }
  if ((school || program) && !args.has('classId')) for (const row of activeClasses) args.append('classIds', String(row.classId))
  const query = useQuery(useAdminQuery('/rankings/' + id + '/results?' + args, results, !(school || program) || !!classes.data && !!activeClasses.length))
  const namesFilter = new URLSearchParams({ pageSize: '100' })
  for (const row of query.data?.items ?? []) namesFilter.append('applicationIds', String(row.applicationId))
  const names = useQuery(useAdminQuery('/admin/reports/applications?' + namesFilter,
    pageOf(z.object({ id: z.number(), candidateName: z.string().nullable() })), !!query.data?.items.length))
  const selectedRow = query.data?.items.find(row => row.applicationId === selected)
  function change(values: Record<string, string>) {
    const next = new URLSearchParams(params)
    if (!('page' in values)) next.delete('page')
    for (const [key, value] of Object.entries(values)) if (value) next.set(key, value); else next.delete(key)
    setSelected(undefined)
    setParams(next)
  }
  const distribution = statistics.preferenceDistribution.map(item => ({ name: item.preferencePosition === null ? 'Без място' : '№ ' + item.preferencePosition, count: item.count }))
  return <>
    <div className="stats-grid commission-statistics">
      <StatisticsCard label="Класирани" value={statistics.assignedCount} />
      <StatisticsCard label="Некласирани" value={statistics.unassignedCount} />
      <StatisticsCard label="Места" value={statistics.availablePlaces} />
    </div>
    <section className="surface candidate-panel"><SectionHeader title="Заетост по паралелки" />
      <Occupancy classes={statistics.classes} inspect={classId => { change({ classId: String(classId), school: '', program: '', assigned: '' }); document.getElementById('ranking-results')?.focus() }} />
    </section>
    {!!distribution.length && <section className="surface candidate-panel"><SectionHeader title="Разпределение по желание" />
      <div className="admin-chart" role="img" aria-label={distribution.map(item => item.name + ': ' + item.count).join(', ')}>
        <ResponsiveContainer width="100%" height={240}><BarChart data={distribution}><CartesianGrid strokeDasharray="3 3" /><XAxis dataKey="name" /><YAxis allowDecimals={false} /><Tooltip /><Bar name="Кандидати" dataKey="count" fill="#22755f" /></BarChart></ResponsiveContainer>
      </div>
    </section>}
    <section className="surface candidate-panel" id="ranking-results" tabIndex={-1}>
      <SectionHeader title="Резултати" description={run.status === 'Published' ? 'Публикувани резултати' : 'Непубликувани резултати'} />
      <div className="form-grid">
        <Select label="Училище" rows={schools.data ?? []} empty="Всички" value={school} set={value => change({ school: value, program: '', classId: '', assigned: value ? 'true' : params.get('assigned') ?? '' })} />
        <Select label="Програма" rows={programs.data?.filter(item => !school || String(item.schoolId) === school) ?? []} empty="Всички"
          value={program} set={value => change({ program: value, classId: '', assigned: value ? 'true' : params.get('assigned') ?? '' })} />
        <label className="field">Паралелка<select className="control" value={params.get('classId') ?? ''} onChange={event => change({ classId: event.target.value })}><option value="">Всички</option>
          {activeClasses.map(row => <option value={row.classId} key={row.classId}>{row.name}</option>)}</select></label>
        <label className="field">Изход<select className="control" value={params.get('assigned') ?? ''} onChange={event => change({ assigned: event.target.value, ...(event.target.value === 'false' ? { classId: '', school: '', program: '' } : {}) })}>
          <option value="">Всички</option><option value="true">Класирани</option><option value="false">Некласирани</option>
        </select></label>
        <form className="commission-search" onSubmit={event => {
          event.preventDefault()
          const fields = new FormData(event.currentTarget)
          change({ registrationNumber: String(fields.get('number') ?? ''), preferencePosition: String(fields.get('position') ?? '') })
        }}><label className="field">Регистрационен номер<input className="control" type="number" min="1" name="number" defaultValue={params.get('registrationNumber') ?? ''} /></label>
          <label className="field">Позиция на желанието<input className="control" type="number" min="1" max="100" name="position" defaultValue={params.get('preferencePosition') ?? ''} /></label>
          <Button variant="outline" type="submit">Филтрирай</Button>
        </form>
      </div>
      {(school || program) && classes.data && !activeClasses.length ? <EmptyState title="Няма паралелки за тези филтри" /> : query.isError ?
        <ErrorState error={query.error} retry={() => void query.refetch()} /> : !query.data ? <SkeletonLoader /> : <>
          {!query.data.items.length ? <EmptyState title="Няма резултати по тези филтри" /> : <DataTable label="Резултати от класирането" rows={query.data.items} rowId={row => row.applicationId} columns={[
            { id: 'number', title: 'Рег. №', render: row => row.registrationNumber },
            { id: 'candidate', title: 'Кандидат', render: row => names.data?.items.find(item => item.id === row.applicationId)?.candidateName ?? '—' },
            { id: 'school', title: 'Училище', render: row => nameOf(schools.data, classes.data?.find(item => item.id === row.classId)?.schoolId) },
            { id: 'class', title: 'Паралелка', render: row => row.className ?? '—' },
            { id: 'position', title: 'Желание', render: row => row.preferencePosition ?? '—' },
            { id: 'score', title: 'Бал', render: row => { const score = row.scores.find(item => item.classId === row.classId); return score ? formatNumber(score.score) : '—' } },
            { id: 'status', title: 'Изход', render: row => row.classId ? 'Класиран' : row.reason === 'NoEligiblePreferences' ? 'Няма допустимо желание' : 'Без място' },
            { id: 'detail', title: 'Действие', render: row => <Button variant="quiet" onClick={() => setSelected(row.applicationId)}>Разбивка</Button> },
          ]} />}
          <Pagination page={query.data.page} pageSize={query.data.pageSize} total={query.data.totalCount} onPage={value => change({ page: String(value) })} />
        </>}
      {selectedRow && <section className="notice">
        <SectionHeader title={'Разбивка · № ' + selectedRow.registrationNumber}><Button variant="quiet" onClick={() => setSelected(undefined)}>Затвори</Button></SectionHeader>
        <p>{selectedRow.className ? selectedRow.className + ' · желание № ' + selectedRow.preferencePosition : 'Няма разпределено място'}</p>
        <p>{policy}</p>
        <dl className="profile-identity">{info.preservedInput?.candidates.find(item => item.applicationId === selected)?.results.map(item =>
          <div key={item.subjectId}><dt>{nameOf(subjects.data, item.subjectId)}</dt><dd>{formatNumber(item.score)}</dd></div>)}</dl>
        {selectedRow.scores.map(score => <details className="score-detail" key={score.classId}><summary>{statistics.classes.find(item => item.classId === score.classId)?.name ?? '№ ' + score.classId} · {formatNumber(score.score)}</summary>
          <p>Стратегия {score.calculation.strategyKey} v{score.calculation.strategyVersion} · {score.calculation.policyVersion}</p>
          <p>Математика {score.mathematics ?? '—'} · Български език {score.bulgarian ?? '—'} · Оценка {score.grade ?? '—'}</p>
          <Calculation calculation={score.calculation} />
        </details>)}
      </section>}
    </section>
  </>
}

export function RankingRun() {
  const id = useParams().id ?? ''
  const [now, setNow] = useState(Date.now)
  const valid = z.guid().safeParse(id).success
  const query = useQuery(useAdminQuery('/rankings/' + id, detail, valid))
  const run = query.data?.run
  const completed = !!run && ['Completed', 'Published'].includes(run.status)
  const stats = useQuery(useAdminQuery('/rankings/' + id + '/statistics', statsSchema, valid && completed))
  const publicationTime = query.data?.preservedInput?.publicationNotBeforeUtc
  useEffect(() => {
    if (!publicationTime) return
    const delay = Date.parse(publicationTime) - Date.now()
    if (delay <= 0) return
    const timer = window.setTimeout(() => setNow(Date.now()), Math.min(delay + 250, 2_147_480_000))
    return () => window.clearTimeout(timer)
  }, [publicationTime, now])
  const publish = useAdminWrite((rowVersion: string) => writeAdmin('/rankings/' + id + '/publish', 'POST', { rowVersion }, runSchema), 'Класирането е публикувано.')
  if (!valid) return <EmptyState title="Невалидно класиране" />
  if (query.isError) return <ErrorState error={query.error} retry={() => void query.refetch()} />
  if (!run || !query.data) return <SkeletonLoader />
  const canPublish = run.status === 'Completed' && !!stats.data && !!publicationTime && Date.parse(publicationTime) <= Math.max(now, Date.now()) &&
    stats.data.classes.every(item => item.remainingPlaces >= 0)
  return <>
    <PageHeader title={'Класиране · версия ' + run.version} description={run.id}><StatusBadge status={run.status} /></PageHeader>
    <section className="surface candidate-panel">
      <dl className="profile-identity">
        <div><dt>Изпълнение</dt><dd>{formatDate(run.completedUtc ?? run.createdUtc)}</dd></div>
        <div><dt>Публикация</dt><dd>{run.publishedUtc ? formatDate(run.publishedUtc) : publicationTime ? 'Непубликувано · от ' + formatDate(publicationTime) : 'Непубликувано'}</dd></div>
        <div><dt>Политика</dt><dd>{query.data.preservedInput?.tiePolicy.version ?? '—'}</dd></div>
        {query.data.sourceHash && <div><dt>Контролна сума на входа</dt><dd className="admin-id">{query.data.sourceHash}</dd></div>}
      </dl>
      {run.failureCode && <p role="alert" className="notice warning">Изпълнението е неуспешно. Код: {run.failureCode}</p>}
      <div className="actions">
        {run.status === 'Completed' && <ConfirmationDialog trigger={<Button disabled={!canPublish || publish.isPending}>{publish.isPending ? 'Публикуване…' : 'Публикувай резултатите'}</Button>}
          title="Публикуване на резултатите" description="Кандидатите ще получат достъп до своите резултати. След публикуване кампанията не допуска ново изпълнение."
          confirm="Публикувай" onConfirm={() => { if (canPublish && !publish.isPending) publish.mutate(run.rowVersion) }} />}
        <Button asChild variant="outline"><Link to="/admin/rankings/history">Към историята</Link></Button>
      </div>
      {publish.isError && <ErrorState error={publish.error} retry={() => void query.refetch()} />}
    </section>
    {completed && (stats.isError ? <ErrorState error={stats.error} /> : !stats.data ? <SkeletonLoader /> : <RunResults id={id} run={run} info={query.data} statistics={stats.data} />)}
    <section className="surface candidate-panel"><SectionHeader title="Журнал на изпълнението" />
      <ol className="commission-events">{query.data.executionLog.map((row, index) => <li key={index}>{row.event} · {formatDate(row.createdUtc)}<small>{row.actorId}</small></li>)}</ol>
    </section>
  </>
}
