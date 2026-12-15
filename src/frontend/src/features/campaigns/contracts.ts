import { z } from 'zod'
import { gateway, pageOf } from '@/services/gateway'

export const instant = z.iso.datetime({ offset: true })
export const stageSchema = z.object({
  id: z.number(), sequence: z.number(), name: z.string(), applicationsOpenUtc: instant, applicationsCloseUtc: instant,
  reviewOpenUtc: instant, correctionDeadlineUtc: instant, publicationNotBeforeUtc: instant,
  window: z.object({ state: z.string(), canSubmit: z.boolean(), canCorrect: z.boolean(), publicationTimeReached: z.boolean() }),
})
export const campaignSchema = z.object({ id: z.number(), name: z.string(), schoolYear: z.string(),
  admissionInformation: z.string(), stages: z.array(stageSchema), isDemo: z.literal(false) })
export const subjectSchema = z.object({ id: z.number(), code: z.string(), name: z.string(), minimumScore: z.number(), maximumScore: z.number(), resultType: z.string() })
const formulaComponent = z.object({ subjectId: z.number(), subjectName: z.string(), minimumScore: z.number(), maximumScore: z.number(), coefficient: z.number(), isRequired: z.boolean() })
const formula = z.object({ name: z.string(), description: z.string(), maximumScore: z.number(), version: z.number(), components: z.array(formulaComponent) })
export const classSchema = z.object({
  id: z.number(), name: z.string(), code: z.string(), description: z.string(), schoolId: z.number(), schoolName: z.string(), programId: z.number(),
  programName: z.string(), capacity: z.number(), eligibilitySubjectId: z.number().nullable(), minimumEligibilityScore: z.number().nullable(), formula,
})
export const schoolSchema = z.object({ id: z.number(), name: z.string(), city: z.string(), description: z.string() })
export const programSchema = z.object({ id: z.number(), schoolId: z.number(), name: z.string(), code: z.string(), description: z.string(), specialty: z.string(), studyProfile: z.string() })
export type ProgramClass = z.infer<typeof classSchema>
export type Subject = z.infer<typeof subjectSchema>
export type Campaign = z.infer<typeof campaignSchema>
export type Stage = z.infer<typeof stageSchema>

const prefix = '/v1/admission'
export const campaignPage = pageOf(campaignSchema)
export const classPage = pageOf(classSchema)
export const getCampaign = (id: number, signal?: AbortSignal) => gateway(prefix + '/campaigns/' + id, campaignSchema, { signal })
export const getClass = (id: number, signal?: AbortSignal) => gateway(prefix + '/classes/' + id, classSchema, { signal })
export async function campaignList(signal?: AbortSignal) {
  const items = await allCatalog('campaigns', campaignSchema, {}, signal)
  return { items, totalCount: items.length, page: 1, pageSize: 100 }
}
export async function allCatalog<T>(resource: string, schema: z.ZodType<T>, filter: Record<string, string>, signal?: AbortSignal) {
  const gathered: T[] = []
  const pageSize = 100
  for (let page = 1; ; page++) {
    const query = new URLSearchParams({ ...filter, page: String(page), pageSize: String(pageSize) })
    const result = await gateway(prefix + '/' + resource + '?' + query, pageOf(schema), { signal })
    gathered.push(...result.items)
    if (page * result.pageSize >= result.totalCount || !result.items.length) return gathered
  }
}
export const stageToStart = (campaign: Campaign) => campaign.stages.toSorted((a, b) => a.sequence - b.sequence)
  .find(stage => ['Scheduled', 'ApplicationsOpen'].includes(stage.window.state))
