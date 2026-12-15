import { useMutation, useQueryClient } from '@tanstack/react-query'
import { toast } from 'sonner'
import { z } from 'zod'
import { json, ownQuery } from '@/features/candidate/api'
import { protectedRequest } from '@/features/auth/session'
import { useSession } from '@/hooks/use-session'
import { pageOf } from '@/services/gateway'

export const entity = z.object({ id: z.number(), name: z.string(), rowVersion: z.string() }).passthrough()
export type Entity = z.infer<typeof entity>
export const entityPage = pageOf(entity)
export const adminPath = (resource: string, id?: number) => '/admin/' + resource + (id === undefined ? '' : '/' + id)
export function useAdmin() {
  const account = useSession()
  return account.kind === 'authenticated' ? account.user : undefined
}
export function useAdminQuery<T>(path: string, schema: z.ZodType<T>, enabled = true) {
  const admin = useAdmin()
  return { ...ownQuery(admin?.id ?? '', path, schema), enabled: !!admin && enabled }
}
export async function allEntities(resource: string, signal?: AbortSignal, filter: Record<string, string> = {}) {
  const rows: Entity[] = []
  for (let page = 1; ; page++) {
    const params = new URLSearchParams({ ...filter, page: String(page), pageSize: '100' })
    const response = await protectedRequest(adminPath(resource) + '?' + params, entityPage, { signal })
    rows.push(...response.items)
    if (!response.items.length || rows.length >= response.totalCount) return rows
  }
}
export function useLookup(resource: string) {
  const admin = useAdmin()
  return { queryKey: ['private', admin?.id ?? '', 'admin-options', resource], enabled: !!admin,
    queryFn: ({ signal }: { signal: AbortSignal }) => allEntities(resource, signal) }
}
export const writeAdmin = <T>(path: string, method: 'POST' | 'PUT', body: unknown, schema: z.ZodType<T>) =>
  protectedRequest(path, schema, json(method, body))
export function useAdminWrite<V, T>(fn: (value: V) => Promise<T>, success: string, after?: (value: T) => void) {
  const client = useQueryClient()
  const admin = useAdmin()
  return useMutation({
    mutationFn: fn,
    onSuccess: async result => {
      toast.success(success)
      after?.(result)
      await client.invalidateQueries({
        predicate: query => query.queryKey[0] === 'catalog' ||
          (query.queryKey[0] === 'private' && query.queryKey[1] === admin?.id),
      })
    },
  })
}
export const nameOf = (rows: Entity[] | undefined, id: unknown) =>
  rows?.find(row => row.id === id)?.name ?? (typeof id === 'number' ? '№ ' + id : '—')
