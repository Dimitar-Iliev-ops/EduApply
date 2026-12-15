import { z } from 'zod'
import { protectedRequest, protectedDocument } from '@/features/auth/session'
import { applicationSchema, applicationPage, historySchema, outcomesSchema, profileSchema, reviewsSchema, scoresSchema, validationSchema } from './contracts'

export function json(method: string, data: unknown): RequestInit {
  return { method, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(data) }
}
export const appPath = (id: number) => '/applications/' + id
export function ownQuery<T>(subject: string, path: string, schema: z.ZodType<T>) {
  return { queryKey: ['private', subject, path], queryFn: ({ signal }: { signal: AbortSignal }) => protectedRequest(path, schema, { signal }) }
}
export const ownProfile = (subject: string) => ownQuery(subject, '/candidates/me', profileSchema)
export const ownApplications = (subject: string, page = 1, pageSize = 15) => ownQuery(subject, '/applications/me?page=' + page + '&pageSize=' + pageSize, applicationPage)
export const ownApplication = (subject: string, id: number) => ownQuery(subject, appPath(id), applicationSchema)
export const ownValidation = (subject: string, id: number) => ownQuery(subject, appPath(id) + '/validation', validationSchema)
export const ownHistory = (subject: string, id: number) => ownQuery(subject, appPath(id) + '/history', historySchema)
export const ownReviews = (subject: string, id: number) => ownQuery(subject, appPath(id) + '/reviews', reviewsSchema)
export const ownScores = (subject: string, id: number) => ownQuery(subject, appPath(id) + '/score-preview', scoresSchema)
export const ownOutcomes = (subject: string, page = 1) => ownQuery(subject, '/rankings/me?page=' + page + '&pageSize=10', outcomesSchema)
export const updateProfile = (data: unknown) => protectedRequest('/candidates/me', profileSchema, json('PUT', data))
export const createApplication = (campaignId: number, stageId: number) => protectedRequest('/applications', applicationSchema, json('POST', { campaignId, stageId }))
export const updateApplication = (id: number, path: string, data: unknown) => protectedRequest(appPath(id) + path, applicationSchema, json('PUT', data))
export const uploadDocument = (id: number, body: FormData) => protectedRequest(appPath(id) + '/documents', applicationSchema, { method: 'POST', body })
export const removeDocument = (id: number, key: string, rowVersion: string) => protectedRequest(appPath(id) + '/documents/' + key, applicationSchema, json('DELETE', { rowVersion }))
export const getDocument = (id: number, key: string, signal: AbortSignal) => protectedDocument(appPath(id) + '/documents/' + key + '?preview=true', { signal })
export const submitApplication = (id: number, action: 'submit' | 'resubmit', rowVersion: string, requestId: string) =>
  protectedRequest(appPath(id) + '/' + action, applicationSchema, json('POST', { rowVersion, requestId }))
