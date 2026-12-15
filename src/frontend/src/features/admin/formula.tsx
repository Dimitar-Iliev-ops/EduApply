import { useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router'
import { z } from 'zod'
import { PageHeader, SectionHeader } from '@/components/common/headers'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { ConfirmationDialog } from '@/components/ui/confirmation-dialog'
import { UnsavedChanges, Calculation } from '@/features/candidate/shared'
import { calculationSchema } from '@/features/candidate/contracts'
import { ApiError, pageOf } from '@/services/gateway'
import { entity, useAdminQuery, useAdminWrite, useLookup, writeAdmin } from './api'

const componentsSchema = z.array(z.object({ subjectId: z.number(), coefficient: z.number(), isRequired: z.boolean() }))
const formulaSchema = entity.extend({
  definitionId: z.guid(), version: z.number(), description: z.string(), strategyKey: z.string(), strategyVersion: z.string(),
  maximumScore: z.number(), decimalPlaces: z.number(), roundingMode: z.string(), isActive: z.boolean(),
  entranceSubjectId: z.number().nullable(), minimumEntranceScore: z.number().nullable(), components: componentsSchema,
})
const strategySchema = z.array(z.object({ key: z.string(), version: z.string(), name: z.string(), description: z.string() }))
export const fullCalculation = calculationSchema.extend({
  strategyKey: z.string(), strategyVersion: z.string(), policyVersion: z.string(),
  issues: z.array(z.object({ code: z.string() })),
})
const issueLabels: Record<string, string> = {
  maximum_score_mismatch: 'Максималният бал не съответства на избраната стратегия и компонентите.',
  mixed_components_required: 'Стратегията изисква поне един изпит и една оценка.',
  invalid_coefficient: 'Коефициентът трябва да е между 0,0001 и 100.',
  required_component_needed: 'Поне един компонент трябва да е задължителен.',
  invalid_subject_scale: 'Проверете диапазона на избрания предмет.',
  unsupported_strategy: 'Тази версия на стратегията не се поддържа.',
}
type Formula = z.infer<typeof formulaSchema>
const strategyNames: Record<string, string> = {
  WeightedExams: 'Претеглена сума на резултатите', ExamAndGrade: 'Изпити и нормализирани оценки',
  SpecializedProgram: 'Програма с входен изпит', NormalizedWeightedExams: 'Нормализирана претеглена средна',
}
type Component = { key: string; subjectId: string; coefficient: string; isRequired: boolean }
const blankComponent = (): Component => ({ key: crypto.randomUUID(), subjectId: '', coefficient: '1', isRequired: true })
const decimal = (value: string) => /^\d+(?:[,.]\d{1,4})?$/.test(value.trim()) ? Number(value.replace(',', '.')) : NaN

function FormulaWorkspace({ existing, edit, refresh }: { existing?: Formula; edit: boolean; refresh?: () => void }) {
  const navigate = useNavigate()
  const [values, setValues] = useState({
    name: existing?.name ?? '', description: existing?.description ?? '', strategyKey: existing?.strategyKey ?? 'WeightedExams',
    strategyVersion: existing?.strategyVersion ?? '1', maximumScore: String(existing?.maximumScore ?? ''), decimalPlaces: existing?.decimalPlaces ?? 2,
    roundingMode: existing?.roundingMode ?? 'ToEven', isActive: existing?.isActive ?? true,
    entranceSubjectId: String(existing?.entranceSubjectId ?? ''), minimumEntranceScore: String(existing?.minimumEntranceScore ?? ''),
  })
  const [rowVersion] = useState(existing?.rowVersion)
  const [rows, setRows] = useState<Component[]>(() => existing?.components.map(row => ({ ...row, key: crypto.randomUUID(),
    subjectId: String(row.subjectId), coefficient: String(row.coefficient) })) ?? [blankComponent()])
  const [inputs, setInputs] = useState<Record<string, string>>({})
  const [dirty, setDirty] = useState(false)
  const [error, setError] = useState('')
  const [stamp, setStamp] = useState('')
  const subjects = useQuery(useLookup('subjects'))
  const strategy = useQuery(useAdminQuery('/admin/formulas/strategies', strategySchema))
  const versions = useQuery(useAdminQuery('/admin/formulas?definitionId=' + existing?.definitionId + '&pageSize=100', pageOf(formulaSchema), !!existing))
  const specialized = values.strategyKey === 'SpecializedProgram'
  const formula = {
    ...values, name: values.name.trim(), maximumScore: decimal(values.maximumScore),
    entranceSubjectId: specialized ? Number(values.entranceSubjectId) : null,
    minimumEntranceScore: specialized ? decimal(values.minimumEntranceScore) : null,
    components: rows.map(row => ({ subjectId: Number(row.subjectId), coefficient: decimal(row.coefficient), isRequired: row.isRequired })),
  }
  const signature = JSON.stringify([formula, inputs])
  const preview = useMutation({
    mutationFn: () => writeAdmin('/admin/formulas/preview', 'POST', {
      formula, version: (existing?.version ?? 0) + (edit ? 1 : 0),
      results: Object.entries(inputs).filter(([subjectId, value]) => value.trim() && rows.some(row => row.subjectId === subjectId))
        .map(([subjectId, value]) => ({ subjectId: Number(subjectId), score: decimal(value) })),
    }, fullCalculation),
    onMutate: () => setStamp(signature),
  })
  const save = useAdminWrite(() => writeAdmin('/admin/formulas' + (existing ? '/' + existing.id : ''), existing ? 'PUT' : 'POST',
    rowVersion ? { ...formula, rowVersion } : formula, formulaSchema), 'Версията е запазена.', result => {
    setDirty(false)
    navigate('/admin/formulas/' + result.id)
  })
  const status = useAdminWrite(() => writeAdmin('/admin/formulas/' + existing?.id + '/status', 'PUT',
    { rowVersion: existing?.rowVersion, isActive: !existing?.isActive }, formulaSchema), 'Активността е обновена.')
  function set<K extends keyof typeof values>(key: K, value: (typeof values)[K]) {
    setDirty(true)
    setValues(current => ({ ...current, [key]: value }))
  }
  function change(index: number, patch: Partial<Component>) {
    setDirty(true)
    setRows(current => current.map((row, i) => i === index ? { ...row, ...patch } : row))
  }
  function move(index: number, offset: number) {
    setDirty(true)
    setRows(current => {
      const next = [...current]
      ;[next[index], next[index + offset]] = [next[index + offset], next[index]]
      return next
    })
  }
  function valid(forPreview: boolean) {
    if (!formula.name || !Number.isFinite(formula.maximumScore) || formula.maximumScore <= 0 ||
      !rows.some(row => row.isRequired) || new Set(rows.map(row => row.subjectId)).size !== rows.length ||
      formula.components.some(row => !row.subjectId || !Number.isFinite(row.coefficient) || row.coefficient < 0.0001 || row.coefficient > 100) ||
      (specialized && (!formula.entranceSubjectId || !Number.isFinite(formula.minimumEntranceScore)))) {
      setError('Проверете името, максимума, уникалните предмети, теглата и задължителните компоненти.')
      return false
    }
    if (forPreview && rows.some(row => inputs[row.subjectId]?.trim() && !Number.isFinite(decimal(inputs[row.subjectId])))) {
      setError('Проверете примерните резултати. Допустими са до четири десетични знака.')
      return false
    }
    setError('')
    return true
  }
  const currentPreview = stamp === signature ? preview.data : undefined
  const list = subjects.data ?? []
  const readOnly = !edit
  const busy = save.isPending || preview.isPending
  return <>
    <UnsavedChanges dirty={dirty && !save.isPending} />
    <PageHeader title={edit ? (existing ? 'Нова версия на формула' : 'Нова формула за бал') : existing?.name ?? 'Формула за бал'}
      description={existing ? 'Запазена версия ' + existing.version + '. Промените по съдържанието създават нова версия.' : 'Изберете стратегия, компоненти и правила за закръгляне.'}>
      <div className="actions"><Button asChild variant="outline"><Link to="/admin/formulas">Към формулите</Link></Button>
        {readOnly && existing && <Button asChild><Link to={'/admin/formulas/' + existing.id + '/edit'}>Нова версия</Link></Button>}
      </div>
    </PageHeader>
    <div className="admin-workspace">
      <section className="surface candidate-panel">
        <SectionHeader title="Конфигурация" />
        {strategy.isError && <ErrorState error={strategy.error} retry={() => void strategy.refetch()} />}
        {subjects.isError && <ErrorState error={subjects.error} retry={() => void subjects.refetch()} />}
        <form onSubmit={event => { event.preventDefault(); if (!busy && valid(false)) save.mutate() }}>
          <fieldset disabled={readOnly || busy}>
            <div className="form-grid">
              <label className="field">Име *<input className="control" required maxLength={150} value={values.name} onChange={event => set('name', event.target.value)} /></label>
              <label className="field">Стратегия *<select className="control" required value={values.strategyKey + ':' + values.strategyVersion} onChange={event => {
                const [strategyKey, strategyVersion] = event.target.value.split(':')
                setDirty(true); setValues(current => ({ ...current, strategyKey, strategyVersion }))
              }}>{!(strategy.data ?? []).some(item => item.key === values.strategyKey && item.version === values.strategyVersion) &&
                <option value={values.strategyKey + ':' + values.strategyVersion}>{strategyNames[values.strategyKey] ?? values.strategyKey}</option>}
                {strategy.data?.map(item => <option key={item.key + ':' + item.version} value={item.key + ':' + item.version}>{strategyNames[item.key] ?? item.name} · v{item.version}</option>)}</select></label>
              <label className="field">Максимален бал *<input className="control" required inputMode="decimal" value={values.maximumScore} onChange={event => set('maximumScore', event.target.value)} /></label>
              <label className="field">Десетични знаци<select className="control" value={values.decimalPlaces} onChange={event => set('decimalPlaces', Number(event.target.value))}>{[0, 1, 2, 3, 4].map(number => <option key={number}>{number}</option>)}</select></label>
              <label className="field">Закръгляне<select className="control" value={values.roundingMode} onChange={event => set('roundingMode', event.target.value)}><option value="ToEven">Към четното</option><option value="AwayFromZero">От нулата</option></select></label>
              <label className="admin-check"><input type="checkbox" checked={values.isActive} onChange={event => set('isActive', event.target.checked)} />Активна версия</label>
              {specialized && <>
                <label className="field">Входен изпит *<select className="control" required value={values.entranceSubjectId} onChange={event => set('entranceSubjectId', event.target.value)}><option value="">Изберете</option>
                  {list.filter(item => item.resultType === 'ExamScore').map(item => <option value={item.id} key={item.id}>{item.name}</option>)}</select></label>
                <label className="field">Минимален входен резултат *<input className="control" inputMode="decimal" required value={values.minimumEntranceScore} onChange={event => set('minimumEntranceScore', event.target.value)} /></label>
              </>}
            </div>
            <label className="field">Описание<textarea className="control" rows={3} value={values.description} maxLength={2000} onChange={event => set('description', event.target.value)} /></label>
            <h3>Компоненти</h3>
            <ol className="admin-components">{rows.map((row, index) => <li key={row.key} className="surface candidate-panel">
              <strong>Компонент {index + 1}</strong>
              <div className="form-grid">
                <label className="field">Предмет {index + 1} *<select required className="control" value={row.subjectId} onChange={event => change(index, { subjectId: event.target.value })}><option value="">Изберете</option>
                  {list.map(item => <option value={item.id} disabled={rows.some((other, otherIndex) => otherIndex !== index && other.subjectId === String(item.id))} key={item.id}>{item.name}</option>)}</select></label>
                <label className="field">Коефициент {index + 1} *<input className="control" required inputMode="decimal" value={row.coefficient} onChange={event => change(index, { coefficient: event.target.value })} /></label>
              </div>
              <label className="admin-check"><input type="checkbox" checked={row.isRequired} onChange={event => change(index, { isRequired: event.target.checked })} />Задължителен</label>
              {!readOnly && <div className="actions">
                <Button aria-label={'Компонент ' + (index + 1) + ' нагоре'} variant="quiet" disabled={index === 0} onClick={() => move(index, -1)}>↑</Button>
                <Button aria-label={'Компонент ' + (index + 1) + ' надолу'} variant="quiet" disabled={index === rows.length - 1} onClick={() => move(index, 1)}>↓</Button>
                <Button variant="outline" disabled={rows.length <= 1} onClick={() => { setDirty(true); setRows(current => current.filter(item => item.key !== row.key)) }}>Премахни</Button>
              </div>}
            </li>)}</ol>
            {!readOnly && <div className="actions"><Button variant="outline" disabled={rows.length >= 32} onClick={() => { setDirty(true); setRows(current => [...current, blankComponent()]) }}>Добави компонент</Button>
              <Button type="submit" disabled={busy}>{save.isPending ? 'Запазване…' : 'Запази формула'}</Button>
              <Button asChild variant="quiet"><Link to={existing ? '/admin/formulas/' + existing.id : '/admin/formulas'}>Отказ</Link></Button>
            </div>}
          </fieldset>
        </form>
        {readOnly && existing && <ConfirmationDialog trigger={<Button variant="outline" disabled={status.isPending}>{existing.isActive ? 'Деактивирай' : 'Активирай'}</Button>}
          title="Промяна на активността" description="Променяте активността на тази версия. Съдържанието и историята ѝ се запазват." confirm="Потвърди" onConfirm={() => status.mutate()} />}
        {error && <p role="alert" className="field-error">{error}</p>}
        {(save.isError || status.isError) && <ErrorState error={save.error ?? status.error} retry={save.error instanceof ApiError && save.error.status === 409 ? refresh : undefined} />}
      </section>
      <section className="surface candidate-panel">
        <SectionHeader title="Проверка на формулата" description="Примерните резултати се изчисляват от услугата за класиране." />
        {rows.filter(row => row.subjectId).map(row => {
          const item = list.find(subject => String(subject.id) === row.subjectId)
          return <label className="field" key={row.key}>{item?.name ?? 'Предмет № ' + row.subjectId}
            <input className="control" inputMode="decimal" placeholder={item ? item.minimumScore + ' – ' + item.maximumScore : undefined}
              value={inputs[row.subjectId] ?? ''} onChange={event => setInputs(current => ({ ...current, [row.subjectId]: event.target.value }))} />
          </label>
        })}
        <Button disabled={busy} onClick={() => { if (valid(true)) preview.mutate() }}>{preview.isPending ? 'Изчисляване…' : 'Изчисли пример'}</Button>
        {preview.isError && stamp === signature && <ErrorState error={preview.error} />}
        {preview.data && !currentPreview && <p className="notice warning">Конфигурацията или резултатите са променени. Изчислете нов пример.</p>}
        {currentPreview && <>
          <Calculation calculation={currentPreview} />
          {!!currentPreview.issues.length && <ul className="validation-list">{currentPreview.issues.map((issue, index) =>
            <li key={issue.code + index}>{issueLabels[issue.code] ?? 'Проверете входните данни (' + issue.code + ').'}</li>)}</ul>}
        </>}
        {existing && <><SectionHeader title="История на версиите" />
          {versions.isError && <ErrorState error={versions.error} />}
          <ol className="commission-events">{versions.data?.items.toSorted((a, b) => b.version - a.version).map(item =>
            <li key={item.id}><Link to={'/admin/formulas/' + item.id}>Версия {item.version} · {item.name}</Link>{item.id === existing.id ? ' · текущ изглед' : ''}</li>)}</ol>
        </>}
      </section>
    </div>
  </>
}

export function FormulaPage({ mode }: { mode: 'new' | 'detail' | 'edit' }) {
  const id = Number(useParams().id)
  const [generation, setGeneration] = useState(0)
  const query = useQuery(useAdminQuery('/admin/formulas/' + id, formulaSchema, mode !== 'new' && Number.isInteger(id) && id > 0))
  if (mode === 'new') return <FormulaWorkspace edit />
  if (!Number.isInteger(id) || id < 1) return <EmptyState title="Невалидна формула" />
  if (query.isError) return <ErrorState error={query.error} retry={() => void query.refetch()} />
  if (!query.data) return <SkeletonLoader />
  return <FormulaWorkspace key={id + ':' + mode + ':' + (mode === 'detail' ? query.data.rowVersion : generation)} existing={query.data} edit={mode === 'edit'} refresh={() => {
    void query.refetch().then(result => { if (result.isSuccess) setGeneration(value => value + 1) })
  }} />
}
