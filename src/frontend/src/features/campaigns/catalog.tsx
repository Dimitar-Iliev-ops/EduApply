import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { ArrowRight, CalendarDays } from 'lucide-react'
import { Link, useParams } from 'react-router'
import { Button } from '@/components/ui/button'
import { Breadcrumbs, PageHeader, SectionHeader } from '@/components/common/headers'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { StatusBadge } from '@/components/common/indicators'
import { DataTable, DataTableToolbar, Pagination, SearchInput } from '@/components/tables/data-table'
import { formatDate, formatNumber } from '@/lib/format'
import { gateway } from '@/services/gateway'

import { stageToStart, campaignSchema, campaignPage, classPage } from './contracts'

export function CampaignsPage() {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const query = useQuery({ queryKey: ['catalog', 'campaigns', page, search],
    queryFn: ({ signal }) => gateway('/v1/admission/campaigns?' + new URLSearchParams({ page: String(page), pageSize: '9', ...(search.trim() && { search: search.trim() }) }), campaignPage, { signal }),
    placeholderData: keepPreviousData })
  return <div className="container content-page">
    <Breadcrumbs trail={[{ title: 'Начало', to: '/' }, { title: 'Кампании' }]} />
    <PageHeader title="Кампании за прием" description="Разгледайте обявените кампании, сроковете и местата в паралелките." />
    <DataTableToolbar><SearchInput label="Търсене на кампания" value={search} onChange={value => { setSearch(value); setPage(1) }} /></DataTableToolbar>
    <div aria-busy={query.isFetching}>
      {query.isPending && <SkeletonLoader />}
      {query.isError && <ErrorState error={query.error} retry={() => void query.refetch()} />}
      {query.isSuccess && (!query.data.items.length
        ? <EmptyState title="Няма открити кампании" description={search ? 'Променете търсенето и опитайте отново.' : 'Обявените кампании ще се появят тук.'} />
        : <div className="catalog-grid">{query.data.items.map(campaign => <article className="surface campaign-card" key={campaign.id}>
          <div className="split"><span className="process-icon"><CalendarDays size={20} aria-hidden /></span>
            {campaign.stages.some(stage => stage.window.canSubmit) && <StatusBadge label="Отворено кандидатстване" tone="success" />}</div>
          <p className="muted">{campaign.schoolYear}</p><h2>{campaign.name}</h2>
          <Button asChild variant="outline"><Link to={'/campaigns/' + campaign.id} aria-label={'Преглед на ' + campaign.name}>Преглед <ArrowRight size={16} aria-hidden /></Link></Button>
        </article>)}</div>)}
    </div>
    {query.isSuccess && <Pagination page={page} pageSize={query.data.pageSize} total={query.data.totalCount} onPage={setPage} />}
  </div>
}

export function CampaignDetail() {
  const { id = '' } = useParams()
  const valid = /^[1-9]\d{0,9}$/.test(id) && Number(id) <= 2147483647
  const [page, setPage] = useState(1)
  const campaign = useQuery({ queryKey: ['catalog', id], enabled: valid, queryFn: ({ signal }) => gateway('/v1/admission/campaigns/' + id, campaignSchema, { signal }) })
  const classes = useQuery({ queryKey: ['catalog', id, 'classes', page], enabled: campaign.isSuccess,
    queryFn: ({ signal }) => gateway('/v1/admission/classes?' + new URLSearchParams({ campaignId: id, page: String(page), pageSize: '20' }), classPage, { signal }) })
  return <div className="container content-page">
    <Breadcrumbs trail={[{ title: 'Начало', to: '/' }, { title: 'Кампании', to: '/campaigns' }, { title: campaign.data?.name ?? 'Кампания' }]} />
    {!valid ? <EmptyState title="Кампанията не е намерена" /> : campaign.isError ? <ErrorState error={campaign.error} retry={() => void campaign.refetch()} />
      : !campaign.data ? <SkeletonLoader /> : <>
        <PageHeader title={campaign.data.name} description={campaign.data.schoolYear}>{stageToStart(campaign.data) && <Button asChild><Link to={"/candidate/applications?campaign=" + campaign.data.id}>Кандидатствайте сега</Link></Button>}</PageHeader>
        {campaign.data.admissionInformation && <p className="campaign-info">{campaign.data.admissionInformation}</p>}
        <SectionHeader title="Срокове за кандидатстване" description="Датите са в местно време за София." />
        <div className="catalog-grid">{campaign.data.stages.map(stage => <article className="surface campaign-card" key={stage.id}>
          <h3>{stage.name}</h3><p>Начало <time dateTime={stage.applicationsOpenUtc}>{formatDate(stage.applicationsOpenUtc)}</time></p>
          <p>Край <time dateTime={stage.applicationsCloseUtc}>{formatDate(stage.applicationsCloseUtc)}</time></p><p>Корекции до {formatDate(stage.correctionDeadlineUtc)}</p><p>Публикуване не преди {formatDate(stage.publicationNotBeforeUtc)}</p>
        </article>)}</div>
        <SectionHeader title="Паралелки" />
        {classes.isError ? <ErrorState error={classes.error} retry={() => void classes.refetch()} /> : !classes.data ? <SkeletonLoader />
          : classes.data.items.length === 0 ? <EmptyState title="Няма обявени паралелки" /> : <>
            <DataTable label="Паралелки" rowId={row => row.id} rows={classes.data.items} columns={[
              { id: 'name', title: 'Паралелка', render: row => <><strong>{row.name}</strong><br />{row.code}</> }, { id: 'school', title: 'Училище', render: row => row.schoolName },
              { id: 'program', title: 'Програма', render: row => row.programName }, { id: 'capacity', title: 'Обявени места', render: row => formatNumber(row.capacity) },
              { id: 'formula', title: 'Балообразуване', render: row => <details><summary>{row.formula.name}</summary><p>{row.formula.description}</p><p>Максимум {formatNumber(row.formula.maximumScore)} точки</p><ul>{row.formula.components.map(component => <li key={component.subjectId}>{component.subjectName} × {formatNumber(component.coefficient)}</li>)}</ul></details> },
            ]} />
            <Pagination page={page} pageSize={classes.data.pageSize} total={classes.data.totalCount} onPage={setPage} />
          </>}
      </>}
  </div>
}
