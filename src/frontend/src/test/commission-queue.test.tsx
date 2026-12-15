import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { QueuePage } from '@/features/commission/queue'

const requests = vi.hoisted(() => ({ protectedRequest: vi.fn() }))
vi.mock('@/features/auth/session', () => ({ protectedRequest: requests.protectedRequest }))
vi.mock('@/hooks/use-session', () => ({ useSession: () => ({ kind: 'authenticated', user: { id: 'reviewer' } }) }))
vi.mock('@/features/campaigns/contracts', async importOriginal => ({
  ...await importOriginal<typeof import('@/features/campaigns/contracts')>(),
  campaignList: async () => ({ items: [] }),
}))

it('preserves filters through server paging and resets the page when sorting', async () => {
  requests.protectedRequest.mockImplementation(async (path: string) => {
    if (path.endsWith('scope-options')) return []
    const params = new URLSearchParams(path.split('?')[1])
    const page = Number(params.get('page'))
    return { page, pageSize: 10, totalCount: 19, items: [{
      id: page, registrationNumber: page, candidateName: 'Кандидат ' + page, campaignId: 7, stageId: 8,
      campaignName: 'Кампания', stageName: 'Етап', status: 'Approved', submittedUtc: null, reviewerId: 'reviewer', documentCount: 2,
    }] }
  })
  const user = userEvent.setup()
  render(<QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
    <MemoryRouter initialEntries={['/commission/applications?campaignId=7&stageId=8&status=Approved&search=Кандидат']}><QueuePage /></MemoryRouter>
  </QueryClientProvider>)
  const table = () => within(screen.getByRole('table', { name: 'Списък със заявления' }))
  expect(await screen.findByRole('button', { name: 'Следваща страница' })).toBeEnabled()
  await user.click(screen.getByRole('button', { name: 'Следваща страница' }))
  expect(await table().findByText('Кандидат 2')).toBeVisible()
  expect(requests.protectedRequest.mock.calls.some(([path]) => /campaignId=7&stageId=8&page=2/.test(path) && path.includes('status=Approved'))).toBe(true)
  await user.click(table().getByRole('button', { name: 'Кандидат' }))
  expect(await table().findByText('Кандидат 1')).toBeVisible()
  expect(requests.protectedRequest.mock.calls.some(([path]) => path.includes('page=1') && path.includes('sortBy=candidateName'))).toBe(true)
})
