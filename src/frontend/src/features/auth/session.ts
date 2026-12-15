import { z } from 'zod'
import { ApiError, gateway, gatewayResponse } from '@/services/gateway'
import { accessSchema, type Login, type Registration, type User } from './contracts'

type SessionState =
  | { kind: 'loading' | 'anonymous' | 'expired' }
  | { kind: 'unavailable'; error: unknown }
  | { kind: 'authenticated'; user: User }

const guest = { kind: 'anonymous' } as const
const lockName = 'eduapply-session-v1'
const listeners = new Set<() => void>()
const channel = typeof BroadcastChannel === 'function' && typeof window !== 'undefined' ? new BroadcastChannel(lockName) : undefined
let state: SessionState = { kind: 'loading' }
let access: z.infer<typeof accessSchema> | undefined
let flight: Promise<void> | undefined
let generation = 0

function publish(next: SessionState) {
  state = next
  for (const listener of listeners) listener()
}

function clear(next: SessionState) {
  generation++
  access = undefined
  publish(next)
}

channel?.addEventListener('message', ({ data }) => {
  if (data === 'changed') clear({ kind: 'expired' })
})

function serialized<T>(work: () => Promise<T>): Promise<T> {
  if (location.protocol !== 'https:' || !navigator.locks) return Promise.reject(new ApiError(400, { code: 'browser_security_required' }))
  return navigator.locks.request(lockName, work)
}

async function authPost<T>(action: string, result: z.ZodType<T>, body?: unknown) {
  const csrf = await gateway('/auth/csrf', z.object({ requestToken: z.string().min(1) }))
  const headers = new Headers({ 'X-CSRF-TOKEN': csrf.requestToken })
  if (body !== undefined) headers.set('Content-Type', 'application/json')
  return gateway('/auth/' + action, result, {
    method: 'POST', headers, body: body === undefined ? undefined : JSON.stringify(body), cache: 'no-store',
  })
}

function accept(result: z.infer<typeof accessSchema>) {
  if (!result.user.isActive || !result.user.registrationCompleted) throw new ApiError(401)
  access = result
  publish({ kind: 'authenticated', user: result.user })
}

async function refresh(initial: boolean, previous?: string) {
  if (flight) return flight
  const started = generation
  flight = serialized(async () => {
    if (started !== generation || (previous && access?.accessToken !== previous)) return
    try {
      const result = await authPost('refresh', accessSchema)
      if (started !== generation) return
      if (previous && access?.user.id !== result.user.id) clear({ kind: 'expired' })
      else accept(result)
    } catch (error) {
      if (started !== generation) return
      if (error instanceof ApiError && error.status === 401) {
        clear(initial ? guest : { kind: 'expired' })
      } else {
        clear({ kind: 'unavailable', error })
      }
    }
  }).catch(error => {
    if (started === generation) clear({ kind: 'unavailable', error })
  }).finally(() => { flight = undefined })
  await flight
}

export const session = {
  state: () => state,
  subscribe(listener: () => void) {
    listeners.add(listener)
    return () => { listeners.delete(listener) }
  },
  bootstrap() {
    if (state.kind !== 'loading') return
    if (location.protocol !== 'https:') { publish(guest); return }
    void refresh(true)
  },
  retry() { publish({ kind: 'loading' }); void refresh(true) },
  async login(input: Login) {
    await serialized(async () => {
      const result = await authPost('login', accessSchema, input)
      generation++
      accept(result)
      channel?.postMessage('changed')
    })
  },
  async register(input: Registration) {
    await serialized(() => authPost('register', z.object({ userId: z.string(), status: z.literal('completed') }), input))
  },
  async forgotPassword(email: string) {
    await serialized(() => authPost('forgot-password', z.object({ message: z.string() }), { email }))
  },
  async resetPassword(input: { email: string; token: string; newPassword: string; confirmPassword: string }) {
    await serialized(async () => {
      await authPost('reset-password', z.undefined(), input)
      clear(guest)
      channel?.postMessage('changed')
    })
  },
  async logout() {
    await serialized(async () => {
      await authPost('logout', z.undefined())
      clear(guest)
      channel?.postMessage('changed')
    })
  },
}

export function protectedRequest<T>(path: string, schema: z.ZodType<T>, options: RequestInit = {}): Promise<T> {
  return withAccess(options, request => gateway(path, schema, request))
}

export function protectedDocument(path: string, options: RequestInit): Promise<Blob> {
  return withAccess(options, async request => {
    const response = await gatewayResponse(path, request, 'application/pdf, image/png, image/jpeg, application/problem+json')
    const type = response.headers.get('Content-Type')?.split(';')[0]
    if (!type || !['application/pdf', 'image/png', 'image/jpeg'].includes(type)) throw new ApiError(502)
    return response.blob()
  })
}

async function withAccess<T>(options: RequestInit, sendRequest: (options: RequestInit) => Promise<T>): Promise<T> {
  const userId = access?.user.id
  if (access && Date.parse(access.expiresUtc) - Date.now() <= 15_000) await refresh(false, access.accessToken)
  options.signal?.throwIfAborted()
  const token = access?.accessToken
  if (!token || access?.user.id !== userId) throw new ApiError(401)
  const send = (bearer: string) => {
    const headers = new Headers(options.headers)
    headers.set('Authorization', 'Bearer ' + bearer)
    return sendRequest({ ...options, headers, cache: 'no-store' })
  }
  try {
    return await send(token)
  } catch (error) {
    if (!(error instanceof ApiError && error.status === 401)) throw error
    if (!['GET', 'HEAD'].includes(options.method?.toUpperCase() ?? 'GET')) {
      if (access?.accessToken === token) clear({ kind: 'expired' })
      throw error
    }
    options.signal?.throwIfAborted()
    await refresh(false, token)
    options.signal?.throwIfAborted()
    if (!access || access.user.id !== userId) throw error
    const renewed = access.accessToken
    try {
      return await send(renewed)
    } catch (retryError) {
      if (retryError instanceof ApiError && retryError.status === 401 && access?.accessToken === renewed) clear({ kind: 'expired' })
      throw retryError
    }
  }
}
