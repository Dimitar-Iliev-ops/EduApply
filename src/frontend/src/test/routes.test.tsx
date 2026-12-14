import { MemoryRouter, Route, Routes } from 'react-router'
import { render, screen } from '@testing-library/react'
import { expect, it, vi } from 'vitest'
import { ProtectedRoute } from '@/routes/protected-route'
import { returnPath } from '@/features/auth/auth-page'
import type { User } from '@/features/auth/contracts'

const account = vi.hoisted(() => ({ value: {} as unknown }))
vi.mock('@/hooks/use-session', () => ({ useSession: () => account.value }))
const user: User = { id: 'candidate', firstName: 'А', lastName: 'Б', email: 'a@example.test', roles: ['Candidate'], isActive: true, registrationCompleted: true }

function candidateRoute() {
  render(<MemoryRouter initialEntries={['/candidate']}><Routes>
    <Route element={<ProtectedRoute role="Candidate" />}><Route path="/candidate" element={<p>Портал</p>} /></Route>
    <Route path="/login" element={<p>Вход</p>} /><Route path="/forbidden" element={<p>Ограничен достъп</p>} />
  </Routes></MemoryRouter>)
}

it.each([
  [{ kind: 'loading' }, 'Проверка на сесията…'],
  [{ kind: 'anonymous' }, 'Вход'],
  [{ kind: 'expired' }, 'Вход'],
  [{ kind: 'authenticated', user }, 'Портал'],
  [{ kind: 'authenticated', user: { ...user, roles: ['Administrator'] } }, 'Ограничен достъп'],
])('resolves protected route state %#', (state, label) => {
  account.value = state
  candidateRoute()
  expect(screen.getByText(label)).toBeVisible()
})

it('preserves only a safe return path in an authorized workspace', () => {
  expect(returnPath(user, '/candidate/anything?view=1')).toBe('/candidate/anything?view=1')
  for (const path of ['//example.com', '/admin', '/candidate/../admin', '/candidate/%2e%2e/admin', '/candidate\\admin']) {
    expect(returnPath(user, path)).toBe('/candidate')
  }
})
