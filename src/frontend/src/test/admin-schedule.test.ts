import { describe, expect, it } from 'vitest'
import { scheduleIssue, sofiaInput, sofiaUtc } from '@/features/admin/schedule'

describe('Sofia admission dates', () => {
  it('converts winter and summer dates using their own timezone offset', () => {
    expect(sofiaUtc('2027-01-15T10:00')).toBe('2027-01-15T08:00:00.000Z')
    expect(sofiaUtc('2027-07-15T10:00')).toBe('2027-07-15T07:00:00.000Z')
    expect(sofiaInput('2027-07-15T07:00:00.000Z')).toBe('2027-07-15T10:00')
  })
  it('rejects both DST gaps and ambiguous times in the repeated hour', () => {
    expect(sofiaUtc('2027-03-28T03:30')).toBeNull()
    expect(sofiaUtc('2027-10-31T03:30')).toBeNull()
  })
  it('accepts shared boundaries only where the service permits them', () => {
    expect(scheduleIssue(['1', '2', '2', '3', '3', '3', '3'])).toBe(false)
    expect(scheduleIssue(['1', '1', '2', '3', '3', '3', '3'])).toBe(true)
    expect(scheduleIssue(['1', '2', '2', '2', '3', '3', '3'])).toBe(true)
    expect(scheduleIssue(['1', '2', '2', '3', '3', '5', '4'])).toBe(true)
  })
})
