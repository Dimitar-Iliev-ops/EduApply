import type { Application } from './contracts'
import type { Stage } from '@/features/campaigns/contracts'

export const canEdit = (app: Application, stage: Stage | undefined) => Boolean(stage && (
  (app.application.status === 'Draft' && ['Scheduled', 'ApplicationsOpen'].includes(stage.window.state))
  || (app.application.status === 'ReturnedForCorrection' && stage.window.canCorrect)
))
export function parseScore(raw: string, minimum: number, maximum: number) {
  const text = raw.trim()
  if (!text) return undefined
  if (!/^\d+(?:[,.]\d{1,4})?$/.test(text)) return null
  const result = Number(text.replace(',', '.'))
  return result >= minimum && result <= maximum ? result : null
}
export function applicationDeadline(app: Application, stage: Stage | undefined) {
  return app.application.status === 'ReturnedForCorrection' ? stage?.correctionDeadlineUtc : stage?.applicationsCloseUtc
}
