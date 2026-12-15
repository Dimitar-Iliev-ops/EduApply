import { useState } from 'react'
import { DndContext, KeyboardSensor, PointerSensor, closestCenter, useSensor, useSensors, type DragEndEvent } from '@dnd-kit/core'
import { SortableContext, arrayMove, sortableKeyboardCoordinates, useSortable, verticalListSortingStrategy } from '@dnd-kit/sortable'
import { useMutation, useQuery } from '@tanstack/react-query'
import { ArrowDown, ArrowUp, GripVertical, Plus, X } from 'lucide-react'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { ErrorState } from '@/components/common/states'
import { SearchInput } from '@/components/tables/data-table'
import { formatNumber } from '@/lib/format'
import type { ProgramClass } from '@/features/campaigns/contracts'
import { ownScores, updateApplication } from './api'
import type { Application } from './contracts'
import { Calculation, UnsavedChanges, useCandidateSubject } from './shared'

function PreferenceItem({ id, index, count, label, disabled, move, remove }: { id: number; index: number; count: number; label: string; disabled: boolean; move: (from: number, to: number) => void; remove: () => void }) {
  const { attributes, listeners, setNodeRef, transform, transition, isDragging } = useSortable({ id, disabled })
  return <li ref={setNodeRef} className={'preference-item surface' + (isDragging ? ' dragging' : '')} style={{ transform: transform ? 'translate3d(' + transform.x + 'px,' + transform.y + 'px,0)' : undefined, transition }}>
    <Button variant="quiet" className="drag-handle" {...attributes} {...listeners} disabled={disabled} aria-label={'Преместване на желание ' + (index + 1)}><GripVertical aria-hidden size={18} /></Button>
    <span className="preference-number">{index + 1}</span><strong>{label}</strong>
    <div className="preference-actions"><Button variant="quiet" disabled={disabled || index === 0} onClick={() => move(index, index - 1)} aria-label={'Нагоре: ' + label}><ArrowUp size={17} aria-hidden /></Button>
      <Button variant="quiet" disabled={disabled || index === count - 1} onClick={() => move(index, index + 1)} aria-label={'Надолу: ' + label}><ArrowDown size={17} aria-hidden /></Button>
      <Button variant="quiet" disabled={disabled} onClick={remove} aria-label={'Премахване: ' + label}><X size={17} aria-hidden /></Button></div>
  </li>
}
export function Preferences({ app, classes, saved }: { app: Application; classes: ProgramClass[]; saved: (app: Application) => void }) {
  const subject = useCandidateSubject()
  const original = app.preferences.toSorted((a, b) => a.position - b.position).map(item => item.classId)
  const [ordered, setOrdered] = useState(original)
  const [search, setSearch] = useState('')
  const [school, setSchool] = useState('')
  const [program, setProgram] = useState('')
  const dirty = JSON.stringify(original) !== JSON.stringify(ordered)
  const scores = useQuery(ownScores(subject, app.application.id))
  const save = useMutation({ mutationFn: () => updateApplication(app.application.id, '/preferences', { classIds: ordered, rowVersion: app.application.rowVersion }),
    onSuccess: data => { saved(data); toast.success('Подредбата на желанията е запазена.') } })
  const sensors = useSensors(useSensor(PointerSensor, { activationConstraint: { distance: 8 } }), useSensor(KeyboardSensor, { coordinateGetter: sortableKeyboardCoordinates }))
  const move = (from: number, to: number) => setOrdered(values => arrayMove(values, from, to))
  const drop = ({ active, over }: DragEndEvent) => { if (over && active.id !== over.id) move(ordered.indexOf(Number(active.id)), ordered.indexOf(Number(over.id))) }
  const visible = classes.filter(item => (!school || String(item.schoolId) === school) && (!program || String(item.programId) === program)
    && (item.name + ' ' + item.schoolName + ' ' + item.programName).toLocaleLowerCase('bg').includes(search.trim().toLocaleLowerCase('bg')))
  const schoolOptions = [...new Map(classes.map(item => [item.schoolId, item.schoolName])).entries()]
  const programOptions = [...new Map(classes.filter(item => !school || String(item.schoolId) === school).map(item => [item.programId, item.programName])).entries()]
  return <section className="candidate-panel"><UnsavedChanges dirty={dirty} /><h2>Подредете желанията си</h2><p className="muted">Поставете най-желаната паралелка първа. Използвайте плъзгане, Space и стрелките от клавиатурата или бутоните нагоре и надолу.</p>
    <div className="preference-workspace"><section><h3>Обявени паралелки</h3>
      <SearchInput label="Търсене на паралелка" value={search} onChange={setSearch} />
      <div className="form-grid"><label className="field">Училище<select className="control" value={school} onChange={event => { setSchool(event.target.value); setProgram('') }}><option value="">Всички училища</option>{schoolOptions.map(([id, name]) => <option key={id} value={id}>{name}</option>)}</select></label>
        <label className="field">Програма<select className="control" value={program} onChange={event => setProgram(event.target.value)}><option value="">Всички програми</option>{programOptions.map(([id, name]) => <option key={id} value={id}>{name}</option>)}</select></label></div>
      <div className="available-classes">{visible.map(item => <article className="surface class-choice" key={item.id}>
        <h4>{item.name}</h4><p>{item.schoolName} · {item.programName}</p><small>{item.code} · {item.capacity} места · максимален бал {formatNumber(item.formula.maximumScore)}</small>
        <details><summary>Формула за бала</summary><p>{item.formula.name} · версия {item.formula.version}</p><ul>{item.formula.components.map(component => <li key={component.subjectId}>{component.subjectName} × {formatNumber(component.coefficient)}{component.isRequired ? ' · задължителен' : ''}</li>)}</ul></details>
        <Button variant="outline" disabled={ordered.includes(item.id) || ordered.length >= 100 || save.isPending} onClick={() => setOrdered(values => [...values, item.id])}><Plus size={16} aria-hidden />{ordered.includes(item.id) ? 'Добавено' : 'Добавяне на желание'}</Button>
      </article>)}</div>{!visible.length && <p className="muted">Няма паралелки с тези филтри.</p>}
    </section><section><h3>Моите желания ({ordered.length}/100)</h3><DndContext sensors={sensors} collisionDetection={closestCenter} onDragEnd={drop}
      accessibility={{ screenReaderInstructions: { draggable: 'Натиснете Space за вдигане, стрелките за преместване, Space за пускане и Escape за отказ.' }, announcements: {
        onDragStart: () => 'Желанието е вдигнато.', onDragOver: ({ over }) => over ? 'Нова позиция ' + (ordered.indexOf(Number(over.id)) + 1) : 'Извън списъка.',
        onDragEnd: () => 'Подредбата е променена. Запазете желанията.', onDragCancel: () => 'Преместването е отказано.',
      } }}>
      <SortableContext items={ordered} strategy={verticalListSortingStrategy}><ol className="preference-list">{ordered.map((id, index) => <PreferenceItem key={id} id={id} index={index} count={ordered.length}
        label={classes.find(item => item.id === id)?.name ?? app.preferences.find(item => item.classId === id)?.className ?? 'Паралелка № ' + id}
        disabled={save.isPending} move={move} remove={() => setOrdered(values => values.filter(value => value !== id))} />)}</ol></SortableContext>
    </DndContext>{!ordered.length && <p className="muted">Добавете поне едно желание от каталога.</p>}
      <Button disabled={!dirty || save.isPending} onClick={() => save.mutate()}>{save.isPending ? 'Запазване…' : 'Запазване на желанията'}</Button>
      <p role="status" className="muted">{dirty ? 'Подредбата още не е запазена.' : 'Показва се запазената подредба.'}</p>
      {save.isError && <ErrorState error={save.error} />}
      <h3>Балообразуване</h3><p className="muted">Балът се изчислява от системата за запазените резултати и желания. Той не гарантира класиране.</p>
      {dirty ? <p>Запазете желанията, за да обновите изчисленията.</p> : scores.isError ? <ErrorState error={scores.error} retry={() => void scores.refetch()} /> : scores.data?.rowVersion === app.application.rowVersion
        ? scores.data.classes.map(item => <details className="score-detail" key={item.classId}><summary>{item.className} · {item.calculation.totalScore === null ? 'Непълен бал' : formatNumber(item.calculation.totalScore)}</summary><Calculation calculation={item.calculation} /></details>) : <p className="muted">Обновяване на бала…</p>}
    </section></div>
  </section>
}
