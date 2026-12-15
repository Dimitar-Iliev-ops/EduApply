import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { Button } from '@/components/ui/button'
import { PageHeader } from '@/components/common/headers'
import { StatusBadge } from '@/components/common/indicators'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { DataTable, Pagination, type Column } from '@/components/tables/data-table'
import { SelectField } from '@/components/forms/fields'
import { formatDate } from '@/lib/format'
import { useSession } from '@/hooks/use-session'
import { scopeParams, ScopeFields, statuses, useFilters } from './filters'
import { queueQuery, type QueueItem } from './api'

const sorts = ['submittedUtc', 'candidateName', 'status', 'registrationNumber']
export function useReviewer() {
  const account = useSession()
  return account.kind === 'authenticated' ? account.user : undefined
}

function QueueSearch({ initial, save }: { initial: string; save: (search: string) => void }) {
  const [value, setValue] = useState(initial)
  return <form className="commission-search" onSubmit={event => { event.preventDefault(); save(value.trim()) }}>
    <label className="field">Име или регистрационен номер<input className="control" type="search" value={value} maxLength={100} onChange={event => setValue(event.target.value)} /></label>
    <Button type="submit">Търсене</Button>
  </form>
}

export function QueuePage({ pending = false }: { pending?: boolean }) {
  const reviewer = useReviewer()
  const filters = useFilters()
  const { params, update } = filters
  const page = Math.max(1, Math.min(2147483647, Math.trunc(Number(params.get('page')) || 1)))
  const search = (params.get('search') ?? '').slice(0, 100)
  const status = pending ? 'Submitted' : statuses.find(([key]) => key === params.get('status'))?.[0] ?? ''
  const sortBy = sorts.find(key => key === params.get('sortBy')) ?? 'submittedUtc'
  const descending = params.get('descending') !== 'false'
  const date = (key: string) => {
    const value = params.get(key) ?? ''
    return /^\d{4}-\d{2}-\d{2}$/.test(value) && Number.isFinite(Date.parse(value)) ? value : ''
  }
  const from = date('from')
  const to = date('to')
  const invalidRange = Boolean(from && to && from > to)
  const request = scopeParams(params)
  request.set('page', String(page))
  request.set('pageSize', '10')
  request.set('sortBy', sortBy)
  request.set('descending', String(descending))
  if (search) request.set('search', search)
  if (status) request.set('status', status)
  if (from) request.set('submittedFromUtc', from + 'T00:00:00Z')
  if (to) request.set('submittedToUtc', new Date(Date.parse(to) + 86_400_000).toISOString())
  const query = useQuery({ ...queueQuery(reviewer?.id ?? '', request), enabled: !!reviewer && !invalidRange })
  const link = (row: QueueItem) => '/commission/applications/' + row.id
  const state = { queue: location.pathname + location.search }
  const columns: Column<QueueItem>[] = [
    { id: 'registrationNumber', title: 'Рег. №', sortable: true, render: row => row.registrationNumber },
    { id: 'candidateName', title: 'Кандидат', sortable: true, render: row => row.candidateName },
    { id: 'scope', title: 'Кампания и етап', render: row => <>{row.campaignName}<br /><small>{row.stageName}</small></> },
    { id: 'submittedUtc', title: 'Подадено на', sortable: true, render: row => row.submittedUtc ? formatDate(row.submittedUtc) : '—' },
    { id: 'status', title: 'Статус', sortable: true, render: row => <StatusBadge status={row.status} /> },
    { id: 'documents', title: 'Документи', render: row => row.documentCount },
    { id: 'reviewer', title: 'Рецензент', render: row => row.reviewerId === reviewer?.id ? 'Вие' : row.reviewerId ?? '—' },
    { id: 'action', title: 'Действие', render: row => <Link to={link(row)} state={state} aria-label={'Отвори заявление № ' + row.registrationNumber}>Отвори</Link> },
  ]
  return <>
    <PageHeader title={pending ? 'Преглед на заявления' : 'Заявления'} description={pending ? 'Подадени заявления, които очакват преглед.' : 'Търсете в подадените заявления по име, номер или статус.'} />
    <section className="surface candidate-panel commission-filters" aria-label="Филтри на заявленията">
      <QueueSearch key={search} initial={search} save={value => update({ search: value })} />
      <div className="form-grid">
        <ScopeFields {...filters} />
        {!pending && <SelectField label="Статус" value={status} onChange={event => update({ status: event.target.value })}
          options={[{ value: '', label: 'Всички статуси' }, ...statuses.map(([value, label]) => ({ value, label }))]} />}
        <label className="field">От дата (UTC)<input type="date" className="control" value={from} onChange={event => update({ from: event.target.value })} /></label>
        <label className="field">До дата включително (UTC)<input type="date" className="control" value={to} onChange={event => update({ to: event.target.value })} /></label>
        <SelectField label="Подредба" value={sortBy + ':' + descending} onChange={event => {
          const [field, direction] = event.target.value.split(':')
          update({ sortBy: field, descending: direction })
        }} options={sorts.flatMap((id, index) => [true, false].map(direction => ({ value: id + ':' + direction, label: ['Дата', 'Име', 'Статус', 'Номер'][index] + (direction ? ' ↓' : ' ↑') })))} />
      </div>
      <Button variant="outline" onClick={filters.clear}>Изчисти филтрите</Button>
    </section>
    {invalidRange ? <p role="alert" className="notice warning">Началната дата трябва да предхожда крайната.</p> :
      query.isError ? <ErrorState error={query.error} retry={() => void query.refetch()} /> :
      !query.data ? <SkeletonLoader /> : <>
        <p role="status">{query.data.totalCount} заявления</p>
        {query.data.items.length ? <>
          <div className="commission-table"><DataTable label="Списък със заявления" rows={query.data.items} rowId={row => row.id}
            columns={columns} sort={{ id: sortBy, descending }} onSort={sort => update({ sortBy: sort.id, descending: String(sort.descending) })} /></div>
          <ul className="commission-cards">{query.data.items.map(row => <li className="surface candidate-panel" key={row.id}>
            <div className="split"><Link to={link(row)} state={state}>№ {row.registrationNumber} · {row.candidateName}</Link><StatusBadge status={row.status} /></div>
            <p>{row.campaignName} · {row.stageName}</p>
            <small>{row.submittedUtc && formatDate(row.submittedUtc)} · Документи: {row.documentCount}</small>
          </li>)}</ul>
        </> : <EmptyState title="Няма заявления за избраните филтри" />}
        <Pagination page={page} pageSize={query.data.pageSize} total={query.data.totalCount} onPage={value => update({ page: String(value) })} />
        {page > 1 && !query.data.items.length && <Button variant="outline" onClick={() => update({ page: '1' })}>Към първа страница</Button>}
      </>}
  </>
}
