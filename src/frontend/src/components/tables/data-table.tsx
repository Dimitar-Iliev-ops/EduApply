import type { ReactNode } from 'react'
import { ArrowDown, ArrowUp, ArrowUpDown, ChevronLeft, ChevronRight, Search } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { formatNumber } from '@/lib/format'

export type Column<T> = { id: string; title: string; render: (row: T) => ReactNode; sortable?: boolean }
export type Sort = { id: string; descending: boolean }

export function DataTable<T>({ label, rows, columns, rowId, sort, onSort }: {
  label: string; rows: T[]; columns: Column<T>[]; rowId: (row: T) => string | number; sort?: Sort; onSort?: (sort: Sort) => void
}) {
  return <div className="table-scroll" tabIndex={0} role="region" aria-label={label}><table>
    <caption className="sr-only">{label}</caption>
    <thead><tr>{columns.map(column => {
      const current = sort?.id === column.id ? sort : undefined
      const Icon = current ? (current.descending ? ArrowDown : ArrowUp) : ArrowUpDown
      return <th key={column.id} scope="col" aria-sort={current ? (current.descending ? 'descending' : 'ascending') : undefined}>
        {column.sortable && onSort ? <button className="table-sort" onClick={() => onSort({ id: column.id, descending: current ? !current.descending : false })}>{column.title}<Icon size={15} aria-hidden /></button> : column.title}
      </th>
    })}</tr></thead>
    <tbody>{rows.map(row => <tr key={rowId(row)}>{columns.map(column => <td key={column.id}>{column.render(row)}</td>)}</tr>)}</tbody>
  </table></div>
}
export function DataTableToolbar({ children }: { children: ReactNode }) {
  return <div className="table-toolbar">{children}</div>
}
export function SearchInput({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) {
  return <label className="search-field"><Search size={18} aria-hidden /><span className="sr-only">{label}</span><input type="search" className="control" placeholder={label} value={value} onChange={event => onChange(event.target.value)} /></label>
}
export function FilterPanel({ children }: { children: ReactNode }) {
  return <details className="filter-panel"><summary>Филтри</summary><div>{children}</div></details>
}
export function Pagination({ page, pageSize, total, onPage }: { page: number; pageSize: number; total: number; onPage: (page: number) => void }) {
  const pages = Math.max(1, Math.ceil(total / pageSize))
  if (pages <= 1) return null
  return <nav className="pagination" aria-label="Страници">
    <Button variant="outline" disabled={page <= 1} aria-label="Предишна страница" onClick={() => onPage(page - 1)}><ChevronLeft size={18} aria-hidden /></Button>
    <span aria-live="polite">Страница {formatNumber(page)} от {formatNumber(pages)}</span>
    <Button variant="outline" disabled={page >= pages} aria-label="Следваща страница" onClick={() => onPage(page + 1)}><ChevronRight size={18} aria-hidden /></Button>
  </nav>
}
