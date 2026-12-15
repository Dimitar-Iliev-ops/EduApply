import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router'
import { ClipboardCheck, FileText, ListChecks } from 'lucide-react'
import { z } from 'zod'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { PageHeader, SectionHeader } from '@/components/common/headers'
import { StatisticsCard, StatusBadge } from '@/components/common/indicators'
import { DataTable, Pagination } from '@/components/tables/data-table'
import { Button } from '@/components/ui/button'
import { type Role } from '@/features/auth/contracts'
import { protectedRequest } from '@/features/auth/session'
import { useSession } from '@/hooks/use-session'
import { pageOf } from '@/services/gateway'
import { formatDate, formatNumber } from '@/lib/format'

const applications = pageOf(z.object({ id: z.number(), registrationNumber: z.number(), status: z.string() }))
const dashboard = z.object({ totalSubmittedApplications: z.number(), pendingReviews: z.number(), approvedApplications: z.number() })
const rankings = pageOf(z.object({ id: z.string(), status: z.string(), version: z.number(), createdUtc: z.iso.datetime({ offset: true }) }))

function CandidateOverview({ subject }: { subject: string }) {
  const [page, setPage] = useState(1)
  const data = useQuery({ queryKey: ['private', subject, 'applications', page], queryFn: ({ signal }) => protectedRequest('/applications/me?pageSize=10&page=' + page, applications, { signal }) })
  if (data.isError) return <ErrorState error={data.error} retry={() => void data.refetch()} />
  if (!data.data) return <SkeletonLoader />
  return <>
    <StatisticsCard label="Мои заявления" value={data.data.totalCount} icon={<FileText size={22} aria-hidden />} />
    <SectionHeader title="Моите заявления"><Button asChild variant="outline"><Link to="/campaigns">Разгледайте кампаниите</Link></Button></SectionHeader>
    {data.data.items.length ? <DataTable rows={data.data.items} rowId={row => row.id} label="Моите заявления" columns={[
      { id: 'number', title: 'Регистрационен номер', render: row => formatNumber(row.registrationNumber) },
      { id: 'status', title: 'Статус', render: row => <StatusBadge status={row.status} /> },
    ]} /> : <EmptyState title="Все още нямате заявления" description="Разгледайте обявените кампании за прием." />}
    <Pagination page={page} pageSize={data.data.pageSize} total={data.data.totalCount} onPage={setPage} />
  </>
}
function CommissionOverview({ subject }: { subject: string }) {
  const data = useQuery({ queryKey: ['private', subject, 'review-summary'], queryFn: ({ signal }) => protectedRequest('/commission/dashboard', dashboard, { signal }) })
  if (data.isError) return <ErrorState error={data.error} retry={() => void data.refetch()} />
  if (!data.data) return <SkeletonLoader />
  return <div className="stats-grid">
    <StatisticsCard label="Подадени заявления" value={data.data.totalSubmittedApplications} icon={<FileText size={21} aria-hidden />} />
    <StatisticsCard label="Очакват преглед" value={data.data.pendingReviews} icon={<ListChecks size={21} aria-hidden />} />
    <StatisticsCard label="Одобрени заявления" value={data.data.approvedApplications} icon={<ClipboardCheck size={21} aria-hidden />} />
  </div>
}
function AdminOverview({ subject }: { subject: string }) {
  const [page, setPage] = useState(1)
  const data = useQuery({ queryKey: ['private', subject, 'rankings', page], queryFn: ({ signal }) => protectedRequest('/rankings?pageSize=10&page=' + page, rankings, { signal }) })
  if (data.isError) return <ErrorState error={data.error} retry={() => void data.refetch()} />
  if (!data.data) return <SkeletonLoader />
  return <>
    <StatisticsCard label="Записи за класиране" value={data.data.totalCount} icon={<ListChecks size={21} aria-hidden />} />
    <SectionHeader title="История на класиранията" />
    {data.data.items.length ? <DataTable rows={data.data.items} rowId={row => row.id} label="История на класиранията" columns={[
      { id: 'version', title: 'Версия', render: row => formatNumber(row.version) },
      { id: 'date', title: 'Създадено', render: row => formatDate(row.createdUtc) },
      { id: 'status', title: 'Статус', render: row => <StatusBadge status={row.status} /> },
    ]} /> : <EmptyState title="Няма записи за класиране" />}
    <Pagination page={page} pageSize={data.data.pageSize} total={data.data.totalCount} onPage={setPage} />
  </>
}
export function WorkspaceHome({ role }: { role: Role }) {
  const current = useSession()
  if (current.kind !== 'authenticated') return null
  const subject = current.user.id
  return <>
    <PageHeader title="Табло" description={role === 'Candidate' ? 'Преглед на вашето кандидатстване.' : role === 'CommissionMember' ? 'Преглед на заявленията в обхвата на комисията.' : 'Преглед на изпълнените и предстоящите класирания.'} />
    {role === 'Candidate' ? <CandidateOverview subject={subject} /> : role === 'CommissionMember' ? <CommissionOverview subject={subject} /> : <AdminOverview subject={subject} />}
  </>
}
