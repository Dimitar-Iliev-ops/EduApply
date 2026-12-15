import { z } from 'zod'
import { pageOf } from '@/services/gateway'
import { instant } from '@/features/campaigns/contracts'

export const personal = z.object({ firstName: z.string(), lastName: z.string(), email: z.string(), phoneNumber: z.string().nullable(),
  dateOfBirth: z.iso.date().nullable(), city: z.string(), addressLine: z.string() })
export const profileSchema = personal.extend({ rowVersion: z.string() })
export const profileInput = z.object({
  dateOfBirth: z.iso.date('Въведете дата на раждане.').refine(value => value >= '1900-01-01' && value <= new Date().toISOString().slice(0, 10), 'Проверете датата на раждане.'),
  city: z.string().trim().min(1, 'Въведете населено място.').max(100, 'До 100 знака.'),
  addressLine: z.string().trim().min(1, 'Въведете адрес.').max(250, 'До 250 знака.'),
})
export const detailsInput = z.object({
  previousSchoolName: z.string().trim().min(1, 'Въведете предишното училище.').max(150, 'До 150 знака.'),
  additionalInformation: z.string().trim().max(1000, 'До 1000 знака.'),
})
export const applicationSummary = z.object({
  id: z.number(), campaignId: z.number(), stageId: z.number(), registrationNumber: z.number(), status: z.string(),
  rowVersion: z.string(), revision: z.number(), submissionRevision: z.number(), createdUtc: instant, submittedUtc: instant.nullable(),
})
export const examSchema = z.object({ subjectId: z.number(), subjectCode: z.string(), score: z.number(), resultType: z.string() })
export const preferenceSchema = z.object({ classId: z.number(), classCode: z.string(), className: z.string(), position: z.number(), scoreFormulaId: z.number(), formulaVersion: z.number() })
export const categories = ['EducationCertificate', 'SupportingDocument'] as const
const category = z.enum(categories)
export const categoryLabels: Record<z.infer<typeof category>, string> = { EducationCertificate: 'Документ за завършено образование', SupportingDocument: 'Допълнителен документ' }
export const documentSchema = z.object({ id: z.guid(), category, fileName: z.string(), contentType: z.string(), length: z.number() })
export const applicationContent = z.object({
  previousSchoolName: z.string(), additionalInformation: z.string(), examResults: z.array(examSchema), preferences: z.array(preferenceSchema), documents: z.array(documentSchema),
})
export const submissionSchema = z.object({ revision: z.number(), createdUtc: instant, payload: applicationContent.extend({ personalInformation: personal }) })
export const applicationSchema = applicationContent.extend({ application: applicationSummary, lastSubmission: submissionSchema.nullable() })
export const applicationPage = pageOf(applicationSummary)
export const issueSchema = z.object({ code: z.string(), field: z.string(), message: z.string() })
export const validationSchema = z.object({ isComplete: z.boolean(), canSubmitNow: z.boolean(), canResubmitNow: z.boolean(), rowVersion: z.string(), issues: z.array(issueSchema) })
export const historySchema = z.array(z.object({ fromStatus: z.string().nullable(), toStatus: z.string(), createdUtc: instant, applicationRevision: z.number() }))
export const reviewsSchema = z.array(z.object({ id: z.number(), submissionRevision: z.number(), decision: z.string().nullable(), comment: z.string(), completedUtc: instant.nullable() }))
export const calculationSchema = z.object({
  totalScore: z.number().nullable(), isValid: z.boolean(), isEligible: z.boolean(), formulaVersion: z.number(), humanReadableFormula: z.string(),
  components: z.array(z.object({ subjectId: z.number(), subjectCode: z.string(), coefficient: z.number(), contribution: z.number().nullable() })),
})
export const scoresSchema = z.object({ rowVersion: z.string(), classes: z.array(z.object({ classId: z.number(), className: z.string(), calculation: calculationSchema })) })
export const outcomesSchema = pageOf(z.object({
  runId: z.guid(), campaignId: z.number(), stageId: z.number(), publishedUtc: instant,
  result: z.object({ applicationId: z.number(), registrationNumber: z.number(), classId: z.number().nullable(), className: z.string().nullable(),
    preferencePosition: z.number().nullable(), reason: z.string(),
    scores: z.array(z.object({ classId: z.number(), score: z.number(), calculation: calculationSchema })),
  }),
}))
export type CandidateProfile = z.infer<typeof profileSchema>
export type Application = z.infer<typeof applicationSchema>
export type Validation = z.infer<typeof validationSchema>
export type ApplicationContent = z.infer<typeof applicationContent>
export type CandidateDocument = z.infer<typeof documentSchema>
export type Outcome = z.infer<typeof outcomesSchema>['items'][number]
export type ClassScores = z.infer<typeof scoresSchema>['classes']
export const issueLabels: Record<string, string> = {
  account_information_required: 'Попълнете данните в профила.',
  birth_date_required: 'Посочете валидна дата на раждане.',
  address_required: 'Попълнете населено място и адрес.',
  previous_school_required: 'Посочете предишното училище.',
  preferences_required: 'Добавете поне едно желание.',
  invalid_preference_order: 'Проверете подредбата на желанията.',
  class_unavailable: 'Едно от желанията вече не е налично.',
  class_eligibility_not_met: 'За едно от желанията минималният резултат не е достигнат.',
  required_result_missing: 'Липсва задължителен изпитен резултат или оценка.',
  invalid_result: 'Резултатът е извън допустимия диапазон.',
  duplicate_result: 'Въведете по един резултат за всеки предмет.',
  required_document_missing: 'Качете документ за завършено образование.',
  invalid_documents: 'Проверете броя и вида на документите.',
  document_unavailable: 'Документът не е достъпен. Качете го отново.',
  document_storage_unavailable: 'Документите са временно недостъпни.',
}
