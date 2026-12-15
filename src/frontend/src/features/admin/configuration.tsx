import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router'
import { z } from 'zod'
import { Button } from '@/components/ui/button'
import { ConfirmationDialog } from '@/components/ui/confirmation-dialog'
import { PageHeader, SectionHeader } from '@/components/common/headers'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { DataTable, Pagination } from '@/components/tables/data-table'
import { FormField } from '@/components/forms/fields'
import { UnsavedChanges } from '@/features/candidate/shared'
import { ApiError, pageOf } from '@/services/gateway'
import { formatDate } from '@/lib/format'
import { adminPath, entity, entityPage, useAdminQuery, useAdminWrite, useLookup, writeAdmin, type Entity } from './api'
import { fieldLabels, resources, type Field } from './resources'
import { scheduleFields, scheduleIssue, sofiaInput, sofiaUtc } from './schedule'

type Value = string | boolean
type Values = Record<string, Value>
const states: Record<string, string> = { Draft: 'Чернова', Active: 'Активна', Archived: 'Архивирана', ExamScore: 'Изпит', Grade: 'Оценка' }

export function ReferenceInput({ field, value, change, error, filter, disabled = false }: {
  field: Field; value: string; change: (value: string) => void; error?: string; filter?: (item: Entity) => boolean; disabled?: boolean
}) {
  const options = useQuery(useLookup(field.resource!))
  const id = 'field-' + field.key
  const rows = (options.data ?? []).filter(filter ?? (() => true))
  return <FormField id={id} label={field.label + (field.optional ? '' : ' *')} error={error}>
    <select id={id} className="control" required={!field.optional} value={value}
      aria-invalid={Boolean(error)} aria-describedby={error ? id + '-error' : undefined}
      disabled={disabled || options.isPending} onChange={event => change(event.target.value)}>
      <option value="">{field.optional ? 'Всички / няма избран запис' : 'Изберете'}</option>
      {value && !rows.some(item => String(item.id) === value) && <option value={value}>№ {value}</option>}
      {rows.map(item => <option key={item.id} value={item.id}>{item.name}{item.version ? ' · v' + String(item.version) : ''}{item.isActive === false ? ' · неактивен' : ''}</option>)}
    </select>
    {options.isError && <ErrorState error={options.error} retry={() => void options.refetch()} />}
  </FormField>
}

function LookupValue({ field, value }: { field: Field; value: unknown }) {
  const data = useQuery(useLookup(field.resource!))
  const item = data.data?.find(row => row.id === value)
  if (typeof value !== 'number') return <>—</>
  return <Link to={'/admin/' + field.resource + '/' + value}>{item?.name ?? '№ ' + value}{item?.version ? ' · v' + String(item.version) : ''}</Link>
}

function FieldValue({ field, value }: { field?: Field; value: unknown }) {
  if (field?.resource) return <LookupValue field={field} value={value} />
  if (field?.kind === 'datetime' && typeof value === 'string') return <time dateTime={value}>{formatDate(value)}</time>
  if (typeof value === 'boolean') return <span className={'badge ' + (value ? 'badge-success' : 'badge-neutral')}>{value ? 'Активен' : 'Неактивен'}</span>
  return <>{typeof value === 'string' ? states[value] ?? value : typeof value === 'number' ? value : '—'}</>
}

function Fields({ fields, values, set, errors }: { fields: Field[]; values: Values; set: (key: string, value: Value) => void; errors: Record<string, string> }) {
  return <div className="form-grid">{fields.map(field => {
    const id = 'field-' + field.key
    const value = values[field.key]
    const error = errors[field.key.toLowerCase()]
    if (field.resource) return <ReferenceInput key={id} field={field} value={String(value ?? '')} change={next => set(field.key, next)} error={error}
      filter={field.key === 'programId' && values.schoolId ? item => String(item.schoolId) === values.schoolId : undefined} />
    if (field.kind === 'checkbox') return <label key={id} className="admin-check"><input type="checkbox" checked={Boolean(value)} onChange={event => set(field.key, event.target.checked)} />{field.label}</label>
    const control = { id, className: 'control', required: !field.optional, value: String(value ?? ''), 'aria-invalid': Boolean(error),
      'aria-describedby': error ? id + '-error' : undefined }
    return <FormField key={id} id={id} label={field.label + (field.optional ? '' : ' *')} error={error}>
      {field.kind === 'textarea' ? <textarea {...control} rows={4} maxLength={field.max} onChange={event => set(field.key, event.target.value)} />
        : field.kind === 'select' ? <select {...control} onChange={event => set(field.key, event.target.value)}>{field.choices?.map(([key, label]) => <option key={key} value={key}>{label}</option>)}</select>
        : <input {...control} type={field.kind === 'datetime' ? 'datetime-local' : field.kind === 'number' ? 'number' : 'text'}
          min={field.min} max={field.kind === 'number' ? field.max : undefined} maxLength={field.kind === 'number' ? undefined : field.max}
          step={field.step} onChange={event => set(field.key, event.target.value)} />}
    </FormField>
  })}</div>
}

function validate(resource: string, fields: Field[], values: Values, existing?: Entity) {
  const errors: Record<string, string> = {}
  const payload: Record<string, unknown> = {}
  for (const field of fields) {
    const value = values[field.key]
    const key = field.key.toLowerCase()
    const trimmed = String(value ?? '').trim()
    if (field.kind === 'checkbox') payload[field.key] = Boolean(value)
    else if (!trimmed && !field.optional) errors[key] = 'Попълнете полето.'
    else if (field.kind === 'datetime') {
      const previous = existing?.[field.key]
      const instant = typeof previous === 'string' && sofiaInput(previous) === trimmed ? previous : sofiaUtc(trimmed)
      if (!instant) errors[key] = 'Изберете еднозначен местен час (София).'
      else payload[field.key] = instant
    } else if (field.kind === 'number' || field.resource) {
      const number = Number(trimmed)
      if (!trimmed) payload[field.key] = null
      else if (!Number.isFinite(number) || number < (field.min ?? 1) || number > (field.max ?? Number.MAX_SAFE_INTEGER)) errors[key] = 'Стойността е извън допустимия диапазон.'
      else payload[field.key] = number
    } else payload[field.key] = trimmed
  }
  if (resource === 'stages' && !Object.keys(errors).length && scheduleIssue(scheduleFields.map(([key]) => new Date(String(payload[key])).toISOString()))) {
    errors.applicationscloseutc = 'Проверете последователността на сроковете в етапа.'
  }
  if (resource === 'subjects' && Number(payload.minimumScore) >= Number(payload.maximumScore)) errors.maximumscore = 'Максимумът трябва да е по-голям от минимума.'
  if (resource === 'classes' && Boolean(payload.eligibilitySubjectId) !== (payload.minimumEligibilityScore != null)) errors.minimumeligibilityscore = 'Посочете и предмет, и резултат за прага.'
  return { errors, payload }
}

function Editor({ resource, existing, reload }: { resource: string; existing?: Entity; reload?: () => void }) {
  const navigate = useNavigate()
  const configuration = resources[resource]
  const [values, setValues] = useState<Values>(() => Object.fromEntries(configuration.fields.map(field => {
    const raw = existing?.[field.key] ?? field.initial ?? ''
    return [field.key, field.kind === 'checkbox' ? Boolean(raw) : field.kind === 'datetime' && typeof raw === 'string' && raw ? sofiaInput(raw) : String(raw)]
  })))
  const [rowVersion] = useState(existing?.rowVersion)
  const [dirty, setDirty] = useState(false)
  const [errors, setErrors] = useState<Record<string, string>>({})
  const save = useAdminWrite((payload: Record<string, unknown>) => writeAdmin(adminPath(resource, existing?.id), existing ? 'PUT' : 'POST',
    existing ? { ...payload, rowVersion } : payload, entity), 'Промените са запазени.', result => {
    setDirty(false)
    navigate('/admin/' + resource + '/' + result.id)
  })
  const remote = save.error instanceof ApiError ? Object.fromEntries(Object.keys(save.error.fields).map(field => [field.toLowerCase(), 'Проверете стойността.'])) : {}
  const back = '/admin/' + resource + (existing ? '/' + existing.id : '')
  return <>
    <UnsavedChanges dirty={dirty && !save.isPending} />
    <PageHeader title={existing ? 'Редактиране: ' + existing.name : 'Нов запис · ' + configuration.title}
      description={resource === 'stages' ? 'Въведете сроковете в местно време за София.' : undefined} />
    <form className="surface candidate-panel" noValidate onSubmit={event => {
      event.preventDefault()
      if (save.isPending) return
      const result = validate(resource, configuration.fields, values, existing)
      setErrors(result.errors)
      if (!Object.keys(result.errors).length) save.mutate(result.payload)
    }}>
      <fieldset disabled={save.isPending}>
        <Fields fields={configuration.fields} values={values} errors={{ ...remote, ...errors }} set={(key, value) => {
          setDirty(true)
          setValues(previous => ({ ...previous, [key]: value, ...(resource === 'classes' && key === 'schoolId' ? { programId: '' } : {}) }))
        }} />
      </fieldset>
      {save.isError && <ErrorState error={save.error} retry={save.error instanceof ApiError && save.error.status === 409 ? reload : undefined} />}
      <div className="actions"><Button type="submit" disabled={save.isPending}>{save.isPending ? 'Запазване…' : 'Запази'}</Button>
        <Button asChild variant="outline"><Link to={back}>Отказ</Link></Button>
      </div>
    </form>
  </>
}

function StageTimeline({ stages }: { stages: Entity[] }) {
  return <ol className="commission-events admin-timeline">{stages.map(stage => <li key={stage.id}>
    <Link to={'/admin/stages/' + stage.id}>Етап {String(stage.sequence)} · {stage.name}</Link>
    <dl>{scheduleFields.map(([key, label]) => <div key={key}><dt>{label}</dt><dd><FieldValue field={{ key, label, kind: 'datetime' }} value={stage[key]} /></dd></div>)}</dl>
  </li>)}</ol>
}

function CampaignStages({ id }: { id: number }) {
  const stages = useQuery(useAdminQuery('/admin/stages?sortBy=sequence&campaignId=' + id + '&pageSize=100', entityPage))
  return <section className="surface candidate-panel"><SectionHeader title="График на приема" />
    {stages.isError ? <ErrorState error={stages.error} /> : !stages.data ? <SkeletonLoader /> : stages.data.items.length ?
      <StageTimeline stages={stages.data.items} /> : <EmptyState title="Кампанията няма етапи" />}
  </section>
}

const campaignCounts = z.object({ campaigns: z.array(z.object({ id: z.number(), stageCount: z.number(), applicationCount: z.number() })) })
const capacityRuns = pageOf(z.object({ id: z.guid(), status: z.string() }))
const capacityClasses = z.array(z.object({ classId: z.number(), availableCapacity: z.number(), assignedCount: z.number(), remainingPlaces: z.number() }))

function ClassCapacity({ row }: { row: Entity }) {
  const published = useQuery(useAdminQuery('/rankings?status=Published&pageSize=1&campaignId=' + row.campaignId, capacityRuns))
  const completed = useQuery(useAdminQuery('/rankings?status=Completed&pageSize=1&campaignId=' + row.campaignId, capacityRuns))
  const run = published.data?.items[0] ?? completed.data?.items[0]
  const classes = useQuery(useAdminQuery('/rankings/' + run?.id + '/classes', capacityClasses, !!run))
  const stats = classes.data?.find(item => item.classId === row.id)
  return <section className="surface candidate-panel"><SectionHeader title="Заетост" />
    {published.isError || completed.isError || classes.isError ? <ErrorState error={published.error ?? completed.error ?? classes.error} /> :
      published.isPending || completed.isPending || (run && classes.isPending) ? <SkeletonLoader /> : stats && run ? <>
        <p>{stats.assignedCount} от {stats.availableCapacity} места · {stats.remainingPlaces} свободни</p>
        <Link to={'/admin/rankings/' + run.id + '?classId=' + row.id}>{run.status === 'Published' ? 'Публикувано класиране' : 'Непубликувано класиране'}</Link>
      </> : <EmptyState title="Няма запазена заетост за паралелката" />}
  </section>
}

function Details({ resource, row, reload, busy }: { resource: string; row: Entity; reload: () => void; busy: boolean }) {
  const cfg = resources[resource]
  const totals = useQuery(useAdminQuery('/admin/reports/dashboard', campaignCounts, resource === 'campaigns'))
  const counts = totals.data?.campaigns.find(item => item.id === row.id)
  const lifecycle = useAdminWrite((action: string) => writeAdmin(adminPath(resource, row.id) + '/' + action, 'POST', { rowVersion: row.rowVersion }, entity), 'Статусът е обновен.')
  return <>
    <PageHeader title={row.name} description={cfg.title}>
      <div className="actions"><Button asChild variant="outline"><Link to={'/admin/' + resource}>Към списъка</Link></Button>
        {!(resource === 'campaigns' && row.status !== 'Draft') && <Button asChild><Link to={'/admin/' + resource + '/' + row.id + '/edit'}>Редактирай</Link></Button>}
      </div>
    </PageHeader>
    <section className="surface candidate-panel"><dl className="profile-identity">
      {cfg.fields.map(field => <div key={field.key}><dt>{field.label}</dt><dd><FieldValue field={field} value={row[field.key]} /></dd></div>)}
      {resource === 'campaigns' && <><div><dt>Статус</dt><dd><FieldValue value={row.status} /></dd></div><div><dt>Етапи</dt><dd>{counts?.stageCount ?? '—'}</dd></div><div><dt>Заявления</dt><dd>{counts?.applicationCount ?? '—'}</dd></div></>}
    </dl>
      {resource === 'campaigns' && <div className="actions">{(['activate', 'archive'] as const).filter(action => action === 'activate' ? row.status === 'Draft' : row.status !== 'Archived').map(action => {
        const label = action === 'activate' ? 'Активирай' : 'Архивирай'
        return <ConfirmationDialog key={action} trigger={<Button variant="outline" disabled={lifecycle.isPending || busy}>{label}</Button>}
          title={label + ' кампанията?'} description={action === 'activate' ? 'Активирането заключва графика и конфигурацията за прием.' : 'Кампанията ще бъде премахната от публичния каталог. Историята се запазва.'}
          confirm={label} onConfirm={() => lifecycle.mutate(action)} />
      })}</div>}
      {lifecycle.isError && <ErrorState error={lifecycle.error} retry={reload} />}
    </section>
    {resource === 'campaigns' && <CampaignStages id={row.id} />}
    {resource === 'stages' && <StageTimeline stages={[row]} />}
    {resource === 'classes' && <ClassCapacity row={row} />}
  </>
}

export function ConfigurationList({ resource }: { resource: string }) {
  const [params, setParams] = useSearchParams()
  const cfg = resources[resource]
  const totals = useQuery(useAdminQuery('/admin/reports/dashboard', campaignCounts, resource === 'campaigns'))
  const page = Math.max(1, Number(params.get('page')) || 1)
  const sortBy = ['name', 'id', 'sequence'].includes(params.get('sortBy') ?? '') ? params.get('sortBy')! : 'name'
  const descending = params.get('descending') === 'true'
  const query = useQuery(useAdminQuery(adminPath(resource) + '?' + new URLSearchParams({ ...Object.fromEntries(params), page: String(page), pageSize: '15', sortBy, descending: String(descending) }), entityPage))
  function update(key: string, value: string) {
    const next = new URLSearchParams(params)
    if (key !== 'page') next.delete('page')
    if (value) next.set(key, value)
    else next.delete(key)
    setParams(next)
  }
  const filter = cfg.filter ?? (cfg.fields.some(field => field.key === 'isActive') ? { key: 'active', label: 'Активност', choices: [['true', 'Активни'], ['false', 'Неактивни']] as [string, string][] } : undefined)
  return <>
    <PageHeader title={cfg.title}><Button asChild><Link to={'/admin/' + resource + '/new'}>Създай</Link></Button></PageHeader>
    <section className="surface candidate-panel admin-toolbar" aria-label="Филтри">
      <form className="commission-search" key={params.get('search') ?? ''} onSubmit={event => {
        event.preventDefault()
        update('search', String(new FormData(event.currentTarget).get('search') ?? '').trim())
      }}><label className="field">Търсене<input type="search" className="control" name="search" maxLength={150} defaultValue={params.get('search') ?? ''} /></label><Button type="submit" variant="outline">Търси</Button></form>
      {filter?.resource && <ReferenceInput field={{ ...filter, optional: true }} value={params.get(filter.key) ?? ''} change={value => update(filter.key, value)} />}
      {resource === 'classes' && <ReferenceInput field={{ key: 'schoolId', label: 'Училище', resource: 'schools', optional: true }} value={params.get('schoolId') ?? ''} change={value => update('schoolId', value)} />}
      {filter?.choices && <label className="field">{filter.label}<select className="control" value={params.get(filter.key) ?? ''} onChange={event => update(filter.key, event.target.value)}><option value="">Всички</option>{filter.choices.map(([value, name]) => <option key={value} value={value}>{name}</option>)}</select></label>}
      <Button variant="quiet" onClick={() => setParams({})}>Изчисти</Button>
    </section>
    {query.isError ? <ErrorState error={query.error} retry={() => void query.refetch()} /> : !query.data ? <SkeletonLoader /> : <>
      {!query.data.items.length ? <EmptyState title="Няма записи по тези филтри" /> : <DataTable label={cfg.title} rows={query.data.items} rowId={row => row.id}
        sort={{ id: sortBy, descending }} onSort={sort => { const next = new URLSearchParams(params); next.delete('page'); next.set('sortBy', sort.id); next.set('descending', String(sort.descending)); setParams(next) }}
        columns={[
          { id: 'name', title: 'Име', sortable: true, render: row => <Link to={'/admin/' + resource + '/' + row.id}>{row.name}</Link> },
          ...(resource === 'campaigns' ? [{ id: 'stages', title: 'Етапи', render: (row: Entity) => totals.data?.campaigns.find(item => item.id === row.id)?.stageCount ?? '—' },
            { id: 'applications', title: 'Заявления', render: (row: Entity) => totals.data?.campaigns.find(item => item.id === row.id)?.applicationCount ?? '—' }] : []),
          ...cfg.primary.map(key => ({ id: key, title: fieldLabels[key] ?? key, sortable: key === 'sequence', render: (row: Entity) => <FieldValue field={cfg.fields.find(field => field.key === key)} value={row[key]} /> })),
        ]} />}
      <Pagination page={page} pageSize={query.data.pageSize} total={query.data.totalCount} onPage={value => update('page', String(value))} />
    </>}
  </>
}

export function ConfigurationDetail({ resource, mode }: { resource: string; mode: 'new' | 'edit' | 'detail' }) {
  const id = Number(useParams().id)
  const query = useQuery(useAdminQuery(adminPath(resource, id), entity, mode !== 'new' && Number.isInteger(id) && id > 0))
  const [reloadVersion, setReloadVersion] = useState(0)
  if (mode === 'new') return <Editor key={resource} resource={resource} />
  if (!Number.isInteger(id) || id < 1) return <EmptyState title="Невалиден запис" />
  if (query.isError) return <ErrorState error={query.error} retry={() => void query.refetch()} />
  if (!query.data) return <SkeletonLoader />
  if (mode === 'edit') return <Editor key={resource + ':' + id + ':' + reloadVersion} resource={resource} existing={query.data} reload={() => {
    void query.refetch().then(result => { if (result.isSuccess) setReloadVersion(version => version + 1) })
  }} />
  return <Details resource={resource} row={query.data} busy={query.isFetching} reload={() => void query.refetch()} />
}
