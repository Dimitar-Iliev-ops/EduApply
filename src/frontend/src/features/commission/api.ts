import { z } from 'zod'
import { pageOf } from '@/services/gateway'
import { instant } from '@/features/campaigns/contracts'
import { applicationSummary, scoresSchema, submissionSchema } from '@/features/candidate/contracts'
import { ownQuery, json } from '@/features/candidate/api'
import { protectedRequest } from '@/features/auth/session'

const root = '/commission'
const queue = pageOf(applicationSummary.pick({ id: true, registrationNumber: true, campaignId: true, stageId: true, status: true, submittedUtc: true }).extend({
  candidateName: z.string(), reviewerId: z.string().nullable(), documentCount: z.number(),
  campaignName: z.string(), stageName: z.string(),
}))
const activity = z.object({
  reviewId: z.number(), applicationId: z.number(), registrationNumber: z.number(),
  reviewerId: z.string(), decision: z.string().nullable(), occurredUtc: instant,
})
const dashboard = z.object({
  totalSubmittedApplications: z.number(), pendingReviews: z.number(), underReviewApplications: z.number(),
  approvedApplications: z.number(), returnedApplications: z.number(), recentReviewActivity: z.array(activity),
})
const detail = z.object({
  application: applicationSummary, submission: submissionSchema, campaignName: z.string(), stageName: z.string(),
  classes: z.array(z.object({ classId: z.number(), schoolName: z.string(), programName: z.string() })),
  canStartReview: z.boolean(), canApprove: z.boolean(), canReturn: z.boolean(),
  reviews: z.array(z.object({
    id: z.number(), submissionRevision: z.number(), reviewerId: z.string(), status: z.string(),
    decision: z.string().nullable(), comment: z.string(), rowVersion: z.string(), startedUtc: instant, completedUtc: instant.nullable(),
  })),
  history: z.array(z.object({ fromStatus: z.string().nullable(), toStatus: z.string(), actorId: z.string(), createdUtc: instant, applicationRevision: z.number() })),
})

export type ReviewDetail = z.infer<typeof detail>
export type QueueItem = z.infer<typeof queue>['items'][number]
export type ReviewActivity = z.infer<typeof activity>
export type ReviewAction = 'start-review' | 'approve' | 'return'
export const commissionPath = (id: number) => root + '/applications/' + id
export const queueQuery = (subject: string, filters: URLSearchParams) => ownQuery(subject, root + '/applications?' + filters, queue)
export const dashboardQuery = (subject: string, filters: URLSearchParams) => ownQuery(subject, root + '/dashboard?' + filters, dashboard)
const scopeOptions = z.array(z.object({ campaignId: z.number(), campaignName: z.string(), stageId: z.number(), stageName: z.string() }))
export const scopeQuery = (subject: string) => ownQuery(subject, root + '/scope-options', scopeOptions)
export const detailQuery = (subject: string, id: number) => ownQuery(subject, commissionPath(id), detail)
export const scoreQuery = (subject: string, id: number, revision: number) => ownQuery(subject, commissionPath(id) + '/score-preview?submissionRevision=' + revision, scoresSchema)
export function decide(id: number, action: ReviewAction, data: ReviewDetail, comment: string) {
  const { rowVersion, submissionRevision } = data.application
  const review = data.reviews.find(item => item.submissionRevision === submissionRevision && item.status === 'InProgress')
  if (action !== 'start-review' && !review) throw new Error('Review revision missing')
  const payload = review && action !== 'start-review' ? { rowVersion, reviewRowVersion: review.rowVersion, comment } : { rowVersion }
  return protectedRequest(commissionPath(id) + '/' + action, detail, json('POST', payload))
}
