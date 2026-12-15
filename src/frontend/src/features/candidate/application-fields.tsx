import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useMutation } from '@tanstack/react-query'
import { toast } from 'sonner'
import { FormField } from '@/components/forms/fields'
import { ErrorState } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import type { ProgramClass, Subject } from '@/features/campaigns/contracts'
import { updateApplication } from './api'
import { detailsInput, type Application } from './contracts'
import { parseScore } from './rules'
import { UnsavedChanges } from './shared'
import { formatNumber } from '@/lib/format'

export function ApplicationFields({ app, saved }: { app: Application; saved: (app: Application) => void }) {
  const form = useForm<z.infer<typeof detailsInput>>({ resolver: zodResolver(detailsInput), defaultValues: {
    previousSchoolName: app.previousSchoolName, additionalInformation: app.additionalInformation,
  } })
  const save = useMutation({ mutationFn: (values: z.infer<typeof detailsInput>) => updateApplication(app.application.id, '', { ...values, rowVersion: app.application.rowVersion }),
    onSuccess: data => { form.reset({ previousSchoolName: data.previousSchoolName, additionalInformation: data.additionalInformation }); saved(data); toast.success('Данните за заявлението са запазени.') } })
  return <form className="candidate-panel" noValidate onSubmit={form.handleSubmit(values => save.mutate(values))}><UnsavedChanges dirty={form.formState.isDirty} /><h2>Предишно образование</h2>
    <FormField id="previousSchoolName" label="Предишно училище" error={form.formState.errors.previousSchoolName?.message}><input className="control" id="previousSchoolName" required {...form.register('previousSchoolName')} aria-invalid={Boolean(form.formState.errors.previousSchoolName)} aria-describedby={form.formState.errors.previousSchoolName ? 'previousSchoolName-error' : undefined} /></FormField>
    <FormField id="additionalInformation" label="Допълнителна информация" error={form.formState.errors.additionalInformation?.message}><textarea className="control" id="additionalInformation" rows={3} {...form.register('additionalInformation')} aria-describedby={form.formState.errors.additionalInformation ? 'additionalInformation-error' : undefined} /></FormField>
    {save.isError && <ErrorState error={save.error} />}<Button type="submit" disabled={!form.formState.isDirty || save.isPending}>{save.isPending ? 'Запазване…' : 'Запазване на данните'}</Button>
  </form>
}
export function ExamFields({ app, subjects, classes, saved }: { app: Application; subjects: Subject[]; classes: ProgramClass[]; saved: (app: Application) => void }) {
  const initial = Object.fromEntries(app.examResults.map(item => [item.subjectId, String(item.score)]))
  const [values, setValues] = useState<Record<number, string>>(initial)
  const [errors, setErrors] = useState<Record<number, string>>({})
  const dirty = JSON.stringify(values) !== JSON.stringify(initial)
  const requiredIds = new Set(classes.filter(item => app.preferences.some(preference => preference.classId === item.id))
    .flatMap(item => [...item.formula.components.filter(component => component.isRequired).map(component => component.subjectId), ...(item.eligibilitySubjectId ? [item.eligibilitySubjectId] : [])]))
  const save = useMutation({ mutationFn: (results: { subjectId: number; score: number }[]) => updateApplication(app.application.id, '/exam-results', { results, rowVersion: app.application.rowVersion }),
    onSuccess: data => { saved(data); toast.success('Резултатите са запазени.') } })
  const submit = () => {
    const issues: Record<number, string> = {}
    const results: { subjectId: number; score: number }[] = []
    subjects.forEach(item => {
      const value = parseScore(values[item.id] ?? '', item.minimumScore, item.maximumScore)
      if (value === null) issues[item.id] = 'Въведете число от ' + formatNumber(item.minimumScore) + ' до ' + formatNumber(item.maximumScore) + ' с до 4 десетични знака.'
      else if (value !== undefined) results.push({ subjectId: item.id, score: value })
    })
    setErrors(issues)
    if (!Object.keys(issues).length) save.mutate(results)
  }
  return <form className="candidate-panel" noValidate onSubmit={event => { event.preventDefault(); submit() }}><UnsavedChanges dirty={dirty} /><h2>Изпитни резултати и оценки</h2>
    <p className="muted">Използвайте точка или запетая за десетичните числа. Необходимите предмети зависят от избраните желания. Празно поле премахва запазения резултат.</p>
    <div className="form-grid">{subjects.map(item => <FormField key={item.id} id={'score-' + item.id} label={item.name + (requiredIds.has(item.id) ? ' · необходим за желание' : '')} error={errors[item.id]} hint={'От ' + formatNumber(item.minimumScore) + ' до ' + formatNumber(item.maximumScore)}>
      <input className="control" id={'score-' + item.id} inputMode="decimal" value={values[item.id] ?? ''} disabled={save.isPending} onChange={event => setValues(previous => ({ ...previous, [item.id]: event.target.value }))} aria-invalid={Boolean(errors[item.id])} aria-describedby={'score-' + item.id + '-hint' + (errors[item.id] ? ' score-' + item.id + '-error' : '')} />
    </FormField>)}</div>
    {!subjects.length && <p className="muted">Няма достъпни предмети за тази кампания.</p>}
    {save.isError && <ErrorState error={save.error} />}<Button type="submit" disabled={!dirty || save.isPending}>{save.isPending ? 'Запазване…' : 'Запазване на резултатите'}</Button>
  </form>
}
