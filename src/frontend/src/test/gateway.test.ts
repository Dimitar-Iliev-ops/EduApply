import { afterEach, expect, it, vi } from 'vitest'
import { z } from 'zod'
import { ApiError, errorMessage, gateway } from '@/services/gateway'

afterEach(() => vi.unstubAllGlobals())

it('explains authoritative submission and duplicate-application conflicts in Bulgarian', () => {
  expect(errorMessage(new ApiError(409, { code: 'submission_period_closed' }))).toContain('статус или период')
  expect(errorMessage(new ApiError(409, { code: 'duplicate_application' }))).toContain('Вече имате заявление')
})

it('uses same-origin cookies, schema validation and a cancellable request', async () => {
  const fetcher = vi.fn(async () => new Response(JSON.stringify({ value: 5 })))
  vi.stubGlobal('fetch', fetcher)
  const ct = new AbortController()
  const request = gateway('/catalog', z.object({ value: z.number() }), { signal: ct.signal })
  expect(await request).toEqual({ value: 5 })
  expect(fetcher).toHaveBeenCalledWith(expect.objectContaining({ pathname: '/api/catalog' }), expect.objectContaining({ credentials: 'same-origin', redirect: 'error', signal: expect.any(AbortSignal) }))
  await expect(gateway('/catalog', z.string())).rejects.toMatchObject({ status: 502 })
})

it('parses safe ProblemDetails fields and rejects paths outside the gateway', async () => {
  const fetcher = vi.fn(async () => new Response(JSON.stringify({ code: 'validation', errors: { email: ['Invalid'] } }), { status: 400 }))
  vi.stubGlobal('fetch', fetcher)
  await expect(gateway('/auth/login', z.unknown())).rejects.toMatchObject({ status: 400, code: 'validation', fields: { email: ['Invalid'] } })
  await expect(gateway('/../internal', z.unknown())).rejects.toThrow('escaped')
  await expect(gateway('//outside.invalid/x', z.unknown())).rejects.toThrow('gateway path')
  expect(fetcher).toHaveBeenCalledOnce()
})
