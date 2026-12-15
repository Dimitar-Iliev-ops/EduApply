import { afterEach, expect, it, vi } from 'vitest'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter } from 'react-router'
import { canEdit, parseScore } from '@/features/candidate/rules'
import { applicationSchema } from '@/features/candidate/contracts'
import { stageSchema } from '@/features/campaigns/contracts'
import { ApiError, errorMessage } from '@/services/gateway'
import { Documents, validateDocument } from '@/features/candidate/documents'

const api = vi.hoisted(() => ({ getDocument: vi.fn() }))
vi.mock('@/features/candidate/api', () => ({ getDocument: api.getDocument }))
const app = applicationSchema.parse({
  application: { id: 1, registrationNumber: 1001, campaignId: 1, stageId: 1, status: 'Draft', revision: 1, submissionRevision: 0, createdUtc: '2026-12-14T10:00:00Z', submittedUtc: null, rowVersion: 'AAAA' },
  previousSchoolName: '', additionalInformation: '', examResults: [], preferences: [],
  documents: [{ id: '36a95770-b5b4-4c93-bd88-172b08f01261', category: 'EducationCertificate', fileName: 'education.pdf', contentType: 'application/pdf', length: 50 }], lastSubmission: null,
})
const stage = stageSchema.parse({ id: 1, sequence: 1, name: 'Stage', applicationsOpenUtc: '2026-12-14T10:00:00Z', applicationsCloseUtc: '2026-12-15T10:00:00Z', reviewOpenUtc: '2026-12-15T10:00:00Z', correctionDeadlineUtc: '2026-12-16T10:00:00Z', publicationNotBeforeUtc: '2026-12-17T10:00:00Z', window: { state: 'ApplicationsOpen', canSubmit: true, canCorrect: false, publicationTimeReached: false } })
afterEach(() => vi.restoreAllMocks())

it('accepts inclusive score boundaries and four decimal comma precision without treating blank as zero', () => {
  expect(parseScore('', 0, 100)).toBeUndefined()
  expect(parseScore('0', 0, 100)).toBe(0)
  expect(parseScore('100', 0, 100)).toBe(100)
  expect(parseScore(' 5,1234 ', 2, 6)).toBe(5.1234)
  for (const value of ['1e2', 'NaN', '-1', '101', '1.12345', '2,5.1']) expect(parseScore(value, 0, 100)).toBeNull()
})
it('locks submitted evidence and respects the explicit correction window and absent public configuration', () => {
  expect(canEdit(app, stage)).toBe(true)
  expect(canEdit(app, undefined)).toBe(false)
  expect(canEdit({ ...app, application: { ...app.application, status: 'Submitted' } }, stage)).toBe(false)
  const returned = { ...app, application: { ...app.application, status: 'ReturnedForCorrection' } }
  expect(canEdit(returned, stage)).toBe(false)
  expect(canEdit(returned, { ...stage, window: { ...stage.window, canCorrect: true } })).toBe(true)
})
it('rejects empty, oversized and unsupported uploads while accepting a file at the exact limit', () => {
  expect(validateDocument({ size: 5 * 1024 * 1024, type: 'application/pdf' })).toBeNull()
  for (const file of [{ size: 0, type: 'image/png' }, { size: 5 * 1024 * 1024 + 1, type: 'image/png' }, { size: 100, type: 'text/html' }]) expect(validateDocument(file)).not.toBeNull()
})
it('loads a private preview through the authenticated client and revokes its object URL on close', async () => {
  const create = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:private-document')
  const revoke = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => {})
  api.getDocument.mockResolvedValue(new Blob(['%PDF'], { type: 'application/pdf' }))
  render(<QueryClientProvider client={new QueryClient()}><MemoryRouter><Documents app={app} editable={false} saved={vi.fn()} /></MemoryRouter></QueryClientProvider>)
  fireEvent.click(screen.getByRole('button', { name: 'Преглед' }))
  await waitFor(() => expect(create).toHaveBeenCalledOnce())
  expect(api.getDocument).toHaveBeenCalledWith(1, app.documents[0].id, expect.any(AbortSignal))
  expect(screen.getByTitle('education.pdf')).toHaveAttribute('sandbox', '')
  fireEvent.click(screen.getByRole('button', { name: 'Затваряне на документа' }))
  await waitFor(() => expect(revoke).toHaveBeenCalledWith('blob:private-document'))
})

it('accepts SQL sequential GUID document ids without imposing an RFC UUID variant', () => {
  expect(applicationSchema.parse({ ...app, documents: [{ ...app.documents[0], id: '9330bf1f-d7db-4244-dfc6-08df59e81e4c' }] }).documents[0].id).toBe('9330bf1f-d7db-4244-dfc6-08df59e81e4c')
})
it('explains a backend deadline denial as a closed action rather than successful submission', () => {
  expect(errorMessage(new ApiError(409, { code: 'application_locked' }))).toContain('Срокът')
})
