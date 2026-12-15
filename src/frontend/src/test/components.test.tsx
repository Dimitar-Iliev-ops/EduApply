import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { DataTable, Pagination } from '@/components/tables/data-table'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { ConfirmationDialog } from '@/components/ui/confirmation-dialog'
import { Button } from '@/components/ui/button'
import { ApiError } from '@/services/gateway'

describe('shared components', () => {
  it('exposes loading and empty feedback and retries an error', async () => {
    const retry = vi.fn()
    const { rerender } = render(<SkeletonLoader />)
    expect(screen.getByRole('status')).toHaveTextContent('Зареждане')
    rerender(<EmptyState title="Няма кампании" />)
    expect(screen.getByRole('heading')).toHaveTextContent('Няма кампании')
    rerender(<ErrorState error={new ApiError(403)} retry={retry} />)
    expect(screen.getByRole('alert')).toHaveTextContent('Нямате достъп')
    await userEvent.click(screen.getByRole('button'))
    expect(retry).toHaveBeenCalledOnce()
  })

  it('signals server sorting and pagination without reordering cached rows', async () => {
    const onSort = vi.fn(), onPage = vi.fn()
    render(<><DataTable label="Кампании" rows={[{ name: 'А' }]} rowId={row => row.name} sort={{ id: 'name', descending: false }}
      columns={[{ id: 'name', title: 'Име', render: row => row.name, sortable: true }]} onSort={onSort} />
      <Pagination page={1} pageSize={1} total={2} onPage={onPage} /></>)
    expect(screen.getByRole('columnheader')).toHaveAttribute('aria-sort', 'ascending')
    await userEvent.click(screen.getByRole('button', { name: 'Име' }))
    expect(onSort).toHaveBeenCalledWith({ id: 'name', descending: true })
    expect(screen.getByRole('button', { name: 'Предишна страница' })).toBeDisabled()
    await userEvent.click(screen.getByRole('button', { name: 'Следваща страница' }))
    expect(onPage).toHaveBeenCalledWith(2)
  })

  it('only invokes a consequential action when confirmed', async () => {
    const confirm = vi.fn()
    render(<ConfirmationDialog trigger={<Button>Отваряне</Button>} title="Потвърждение" description="Тест на диалог" confirm="Потвърди" onConfirm={confirm} />)
    await userEvent.click(screen.getByRole('button', { name: 'Отваряне' }))
    await userEvent.click(screen.getByRole('button', { name: 'Отказ' }))
    expect(confirm).not.toHaveBeenCalled()
    await userEvent.click(screen.getByRole('button', { name: 'Отваряне' }))
    await userEvent.click(screen.getByRole('button', { name: 'Потвърди' }))
    expect(confirm).toHaveBeenCalledOnce()
  })
})
