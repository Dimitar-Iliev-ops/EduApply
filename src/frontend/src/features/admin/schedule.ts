import { sofia } from '@/lib/format'

const local = new Intl.DateTimeFormat('sv-SE', {
  timeZone: sofia, year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
})
export const sofiaInput = (iso: string) => local.format(new Date(iso)).replace(' ', 'T')

export function sofiaUtc(value: string) {
  if (!/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/.test(value)) return null
  const wall = Date.parse(value + ':00Z')
  if (!Number.isFinite(wall)) return null
  const candidates = [2, 3].map(offset => new Date(wall - offset * 3_600_000).toISOString())
    .filter(iso => sofiaInput(iso) === value)
  return candidates.length === 1 ? candidates[0] : null
}

export const scheduleFields = [
  ['applicationsOpenUtc', 'Начало на кандидатстването'],
  ['applicationsCloseUtc', 'Край на кандидатстването'],
  ['reviewOpenUtc', 'Начало на прегледа'],
  ['correctionDeadlineUtc', 'Краен срок за корекции'],
  ['reviewCloseUtc', 'Край на прегледа'],
  ['rankingAvailableUtc', 'Класиране от'],
  ['publicationNotBeforeUtc', 'Публикуване от'],
] as const

export function scheduleIssue(values: string[]) {
  return values.some((value, index) => index > 0 && (value < values[index - 1] ||
    ((index === 1 || index === 3) && value === values[index - 1])))
}
