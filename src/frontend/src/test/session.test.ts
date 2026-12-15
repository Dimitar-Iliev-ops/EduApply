import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { z } from 'zod'

const user = { id: 'candidate', email: 'candidate@example.test', firstName: 'А', lastName: 'Б',
  isActive: true, registrationCompleted: true, roles: ['Candidate'] }
const testAccess = (accessToken: string) => ({ accessToken, user, expiresUtc: new Date(Date.now() + 300_000).toISOString() })
const response = (data: unknown, status = 200) => Response.json(data, { status })
const credentials = { email: user.email, password: 'synthetic-only' }

beforeEach(() => {
  vi.resetModules()
  vi.stubGlobal('BroadcastChannel', undefined)
  vi.stubGlobal('navigator', { locks: { request: async (_name: string, operation: () => Promise<unknown>) => operation() } })
})
afterEach(() => vi.unstubAllGlobals())

it('coordinates concurrent 401 reads and retries each once with the new token', async () => {
  let refreshes = 0
  const headers: (string | null)[] = []
  vi.stubGlobal('fetch', vi.fn(async (url: URL, init: RequestInit) => {
    const authorization = new Headers(init.headers).get('Authorization')
    if (url.pathname === '/api/auth/csrf') return response({ requestToken: 'csrf' })
    if (url.pathname === '/api/auth/login') return response(testAccess('initial'))
    if (url.pathname === '/api/auth/refresh') {
      expect(authorization).toBeNull()
      expect(new Headers(init.headers).get('X-CSRF-TOKEN')).toBe('csrf')
      refreshes++
      return response(testAccess('renewed'))
    }
    headers.push(authorization)
    return authorization === 'Bearer renewed' ? response({ allowed: true }) : response({}, 401)
  }))
  const { session, protectedRequest } = await import('@/features/auth/session')
  await session.login(credentials)
  const schema = z.object({ allowed: z.boolean() })
  const results = await Promise.all([protectedRequest('/one', schema), protectedRequest('/two', schema)])
  expect(results).toEqual([{ allowed: true }, { allowed: true }])
  expect(refreshes).toBe(1)
  expect(headers).toEqual(['Bearer initial', 'Bearer initial', 'Bearer renewed', 'Bearer renewed'])
})

it('expires a revoked session without retrying a failed refresh or storing credentials', async () => {
  const calls: string[] = []
  vi.stubGlobal('fetch', vi.fn(async (url: URL) => {
    calls.push(url.pathname)
    if (url.pathname === '/api/auth/csrf') return response({ requestToken: 'csrf' })
    if (url.pathname === '/api/auth/login') return response(testAccess('initial'))
    return response({}, 401)
  }))
  const { session, protectedRequest } = await import('@/features/auth/session')
  await session.login(credentials)
  await expect(protectedRequest('/owned', z.unknown())).rejects.toMatchObject({ status: 401 })
  await expect(protectedRequest('/owned', z.unknown())).rejects.toMatchObject({ status: 401 })
  expect(session.state().kind).toBe('expired')
  expect(calls.filter(path => path === '/api/auth/refresh')).toHaveLength(1)
  expect(calls.filter(path => path === '/api/owned')).toHaveLength(1)
  expect(localStorage.length + sessionStorage.length).toBe(0)
})

it('never automatically replays writes or refreshes a role denial', async () => {
  const calls: string[] = []
  vi.stubGlobal('fetch', vi.fn(async (url: URL, options: RequestInit) => {
    calls.push(url.pathname)
    if (url.pathname === '/api/auth/csrf') return response({ requestToken: 'csrf' })
    if (url.pathname === '/api/auth/login') return response(testAccess('initial'))
    return response({}, options.method === 'POST' ? 401 : 403)
  }))
  const { session, protectedRequest } = await import('@/features/auth/session')
  await session.login(credentials)
  await expect(protectedRequest('/restricted', z.unknown())).rejects.toMatchObject({ status: 403 })
  await expect(protectedRequest('/change', z.unknown(), { method: 'POST' })).rejects.toMatchObject({ status: 401 })
  expect(calls).toEqual(['/api/auth/csrf', '/api/auth/login', '/api/restricted', '/api/change'])
  expect(session.state().kind).toBe('expired')
})
