import { scheduleFields } from './schedule'

export type Field = {
  key: string
  label: string
  kind?: 'text' | 'textarea' | 'number' | 'checkbox' | 'select' | 'reference' | 'datetime'
  optional?: boolean
  min?: number
  max?: number
  step?: number
  choices?: [string, string][]
  resource?: string
  initial?: string | number | boolean
}

const name: Field = { key: 'name', label: 'Име', max: 150 }
const code: Field = { key: 'code', label: 'Код', max: 32 }
const description: Field = { key: 'description', label: 'Описание', kind: 'textarea', optional: true, max: 2000 }
const active: Field = { key: 'isActive', label: 'Активен запис', kind: 'checkbox', initial: true }
export const reference = (key: string, label: string, resource: string, optional = false): Field =>
  ({ key, label, resource, optional, kind: 'reference' })
const campaign = reference('campaignId', 'Кампания', 'campaigns')
const school = reference('schoolId', 'Училище', 'schools')
export const resources: Record<string, { title: string; fields: Field[]; primary: string[]; filter?: Field }> = {
  campaigns: { title: 'Кампании', fields: [name, { key: 'academicYearStart', label: 'Начална учебна година', kind: 'number', min: 2000, max: 2200 }, { ...description, key: 'admissionInformation', label: 'Условия за прием' }],
    primary: ['academicYearStart', 'status'], filter: { key: 'status', label: 'Статус', choices: [['Draft', 'Чернова'], ['Active', 'Активна'], ['Archived', 'Архивирана']] } },
  stages: { title: 'Етапи', fields: [campaign, name, { key: 'sequence', label: 'Пореден номер', kind: 'number', min: 1, max: 100 }, ...scheduleFields.map(([key, label]) => ({ key, label, kind: 'datetime' as const }))], primary: ['campaignId', 'sequence', 'applicationsOpenUtc', 'applicationsCloseUtc'], filter: campaign },
  schools: { title: 'Училища', fields: [name, code, { key: 'city', label: 'Град', max: 100 }, description, active], primary: ['code', 'city', 'isActive'] },
  programs: { title: 'Специалности и програми', fields: [name, code, school, { key: 'specialty', label: 'Специалност', optional: true, max: 150 }, { key: 'studyProfile', label: 'Профил', optional: true, max: 150 }, description, active], primary: ['schoolId', 'specialty', 'isActive'], filter: school },
  classes: { title: 'Паралелки', fields: [campaign, school, reference('programId', 'Програма', 'programs'), name, code, { key: 'capacity', label: 'Капацитет', kind: 'number', min: 1, max: 1000 },
    reference('scoreFormulaId', 'Формула за бал', 'formulas'), reference('eligibilitySubjectId', 'Предмет за минимален праг', 'subjects', true),
    { key: 'minimumEligibilityScore', label: 'Минимален резултат за допустимост', kind: 'number', min: 0, max: 1000, step: 0.0001, optional: true }, description, active], primary: ['campaignId', 'schoolId', 'programId', 'capacity', 'scoreFormulaId', 'isActive'], filter: campaign },
  subjects: { title: 'Учебни предмети', fields: [name, code, { key: 'resultType', label: 'Тип резултат', kind: 'select', initial: 'ExamScore', choices: [['ExamScore', 'Изпит'], ['Grade', 'Оценка']] },
    { key: 'minimumScore', label: 'Минимум', kind: 'number', min: 0, max: 1000, initial: 0, step: 0.0001 },
    { key: 'maximumScore', label: 'Максимум', kind: 'number', min: 0.0001, max: 1000, step: 0.0001 }, active], primary: ['code', 'resultType', 'minimumScore', 'maximumScore', 'isActive'] },
  formulas: { title: 'Формули за бал', fields: [name, active], primary: ['version', 'maximumScore', 'isActive'] },
}
export const fieldLabels: Record<string, string> = {
  status: 'Статус', isActive: 'Активност', version: 'Версия', maximumScore: 'Максимален бал',
  ...Object.fromEntries(Object.values(resources).flatMap(resource => resource.fields.map(field => [field.key, field.label]))),
}
