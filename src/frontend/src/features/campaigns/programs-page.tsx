import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { PageHeader } from '@/components/common/headers'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { SelectField } from '@/components/forms/fields'
import { SearchInput, Pagination } from '@/components/tables/data-table'
import { allCatalog, schoolSchema, programSchema, campaignList } from './contracts'

export function ProgramsPage() {
  const [school, setSchool] = useState('')
  const [campaign, setCampaign] = useState('')
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const filters: Record<string, string> = campaign ? { campaignId: campaign } : {}
  const schools = useQuery({ queryKey: ['catalog', 'schools', campaign], queryFn: ({ signal }) => allCatalog('schools', schoolSchema, filters, signal) })
  const campaigns = useQuery({ queryKey: ['catalog', 'active'], queryFn: ({ signal }) => campaignList(signal) })
  const programs = useQuery({ queryKey: ['catalog', 'programs', campaign, school, search], queryFn: ({ signal }) =>
    allCatalog('programs', programSchema, { ...filters, ...(school ? { schoolId: school } : {}), ...(search.trim() ? { search: search.trim() } : {}) }, signal) })
  const names = new Map(schools.data?.map(record => [record.id, record.name]))
  return <div className="container content-page">
    <PageHeader title="Училища и програми" description="Намерете програмите в обявените кампании за прием." />
    <div className="candidate-filters">
      <SelectField label="Кампания" value={campaign} onChange={event => { setCampaign(event.target.value); setSchool(''); setPage(1) }} options={[{ value: '', label: 'Всички кампании' }, ...(campaigns.data?.items ?? []).map(item => ({ value: String(item.id), label: item.name }))]} />
      <SelectField label="Училище" value={school} onChange={event => { setSchool(event.target.value); setPage(1) }} options={[{ value: '', label: 'Всички училища' }, ...(schools.data ?? []).map(item => ({ value: String(item.id), label: item.name + ' · ' + item.city }))]} />
      <SearchInput label="Потърсете програма" value={search} onChange={value => { setSearch(value); setPage(1) }} />
    </div>
    {(schools.isError || campaigns.isError) && <ErrorState error={schools.error ?? campaigns.error} retry={() => { void schools.refetch(); void campaigns.refetch() }} />}
    {programs.isPending ? <SkeletonLoader /> : programs.isError ? <ErrorState error={programs.error} retry={() => void programs.refetch()} /> :
      programs.data.length ? <><div className="catalog-grid">{programs.data.slice((page - 1) * 12, page * 12).map(program => <article className="surface campaign-card" key={program.id}>
        <p className="muted">{names.get(program.schoolId) ?? 'Училище ' + program.schoolId}</p><h2>{program.name}</h2><p>{program.specialty || program.studyProfile}</p>
        {program.description && <p className="muted">{program.description}</p>}
      </article>)}</div><Pagination page={page} pageSize={12} total={programs.data.length} onPage={setPage} /></> :
      <EmptyState title="Няма открити програми" description="Променете избраните филтри или потърсете друга програма." />}
    <p className="auth-switch"><Link to={campaign ? '/campaigns/' + campaign : '/campaigns'}>Вижте паралелките и сроковете</Link></p>
  </div>
}
