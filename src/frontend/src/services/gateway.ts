import { z } from 'zod'

export class ApiError extends Error {
  status: number
  code?: string
  fields: Record<string, string[]>
  correlationId?: string

  constructor(status: number, problem?: unknown) {
    super('Gateway request failed')
    this.status = status
    const parsed = problemSchema.safeParse(problem)
    this.code = parsed.data?.code
    this.fields = parsed.data?.errors ?? {}
    this.correlationId = parsed.data?.correlationId
  }
}

const problemSchema = z.object({
  code: z.string().optional(),
  errors: z.record(z.string(), z.array(z.string())).optional(),
  correlationId: z.string().optional(),
})

export function errorMessage(error: unknown) {
  if (!(error instanceof ApiError)) return 'Връзката е прекъсната. Опитайте отново.'
  if (error.code === 'registration_pending') return 'Профилът се подготвя. Опитайте отново със същите данни.'
  if (error.code === 'browser_security_required') return 'Отворете защитената версия на сайта в актуален браузър.'
  if (error.code === 'submission_period_closed') return 'Заявлението не може да бъде изпратено в текущия статус или период. Презаредете го и проверете срока.'
  if (error.code === 'duplicate_application') return 'Вече имате заявление за тази кампания. Отворете го от списъка със заявления.'
  if (['submission_closed', 'correction_closed', 'application_locked', 'submission_window_closed', 'correction_window_closed'].includes(error.code ?? '')) return 'Срокът за това действие е изтекъл. Презаредете заявлението.'
  switch (error.status) {
    case 400: return 'Проверете въведените данни.'
    case 401: return 'Проверете данните за вход или влезте отново.'
    case 403: return 'Нямате достъп до тази информация.'
    case 404: return 'Търсената информация не е намерена.'
    case 409: return 'Данните вече съществуват или са променени. Проверете ги и опитайте отново.'
    case 429: return 'Твърде много опити. Изчакайте и опитайте отново.'
    default: return 'Услугата е временно недостъпна. Опитайте отново.'
  }
}

const base = import.meta.env.VITE_API_BASE_URL || '/api'
if (!/^\/[a-zA-Z0-9_-]+(?:\/[a-zA-Z0-9_-]+)*$/.test(base)) {
  throw new Error('VITE_API_BASE_URL must be a same-origin path such as /api')
}

export async function gatewayResponse(path: string, options: RequestInit = {}, accept = 'application/json, application/problem+json'): Promise<Response> {
  if (!/^\/(?!\/)/.test(path) || path.includes('\\')) throw new Error('Expected a gateway path')
  const target = new URL(base + path, window.location.origin)
  if (target.origin !== window.location.origin || !target.pathname.startsWith(base + '/')) {
    throw new Error('Request escaped the configured gateway path')
  }
  const headers = new Headers(options.headers)
  headers.set('Accept', accept)
  const signal = options.signal ? AbortSignal.any([options.signal, AbortSignal.timeout(35_000)]) : AbortSignal.timeout(35_000)
  const response = await fetch(target, { ...options, signal, headers, credentials: 'same-origin', redirect: 'error' })
  if (!response.ok) throw new ApiError(response.status, await response.json().catch(() => undefined))
  return response
}

export async function gateway<T>(path: string, schema: z.ZodType<T>, options: RequestInit = {}): Promise<T> {
  const response = await gatewayResponse(path, options)
  const parsed = schema.safeParse(response.status === 204 ? undefined : await response.json().catch(() => null))
  if (!parsed.success) throw new ApiError(502)
  return parsed.data
}

export function pageOf<T>(item: z.ZodType<T>) {
  return z.object({ items: z.array(item), totalCount: z.number().int().nonnegative(), page: z.number().int(), pageSize: z.number().int() })
}
