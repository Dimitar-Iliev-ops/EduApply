import { useState } from 'react'
import { DndContext, KeyboardSensor, PointerSensor, useSensor, useSensors } from '@dnd-kit/core'
import { arrayMove, SortableContext, sortableKeyboardCoordinates, useSortable } from '@dnd-kit/sortable'
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, XAxis, YAxis } from 'recharts'
import { GripVertical } from 'lucide-react'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { ConfirmationDialog } from '@/components/ui/confirmation-dialog'
import { PageHeader, SectionHeader } from '@/components/common/headers'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { CapacityIndicator, ScoreBreakdown, StatisticsCard, StatusBadge, StepIndicator, Timeline } from '@/components/common/indicators'
import { DataTable, DataTableToolbar, FilterPanel, Pagination, SearchInput, type Sort } from '@/components/tables/data-table'
import { DateTimePicker, FileUploader, SelectField } from '@/components/forms/fields'

const samples = [{ name: 'Математика', room: 12 }, { name: 'Езици', room: 8 }, { name: 'Изкуства', room: 5 }]
function SortableRow({ name }: { name: string }) {
  const { setNodeRef, attributes, listeners, transform, transition } = useSortable({ id: name })
  return <li ref={setNodeRef} style={{ transform: transform ? `translate(${transform.x}px, ${transform.y}px)` : undefined, transition }}>
    <Button variant="quiet" {...attributes} {...listeners} aria-label={'Преместване на ' + name}><GripVertical size={17} aria-hidden />{name}</Button>
  </li>
}
export default function DesignPreview() {
  const [order, setOrder] = useState(samples.map(row => row.name))
  const [date, setDate] = useState('')
  const [search, setSearch] = useState('')
  const [filter, setFilter] = useState('')
  const [page, setPage] = useState(1)
  const [sort, setSort] = useState<Sort>()
  const sensors = useSensors(useSensor(PointerSensor), useSensor(KeyboardSensor, { coordinateGetter: sortableKeyboardCoordinates }))
  const rows = samples.filter(row => row.name.toLowerCase().includes(search.toLowerCase()) && (!filter || row.room >= 8)).sort((a, b) => sort?.descending ? b.room - a.room : a.room - b.room)
  return <main className="container content-page demo-grid">
    <PageHeader title="Компоненти на EduApply" description="Примерни данни за проверка на интерфейса." />
    <section className="surface"><SectionHeader title="Форми и действия" />
      <div className="stats-grid">
        <SelectField label="Паралелка" options={samples.map(row => ({ value: row.name, label: row.name }))} />
        <DateTimePicker label="Срок" value={date} onChange={setDate} />
        <FileUploader onFiles={files => { if (files.length) toast.success('Файлът е избран.') }} />
      </div>
      <ConfirmationDialog trigger={<Button variant="outline">Преглед на потвърждение</Button>} title="Потвърдете действието" description="Това е пример за диалог за потвърждение." confirm="Потвърждаване" onConfirm={() => toast.success('Действието е потвърдено.')} />
    </section>
    <section className="surface"><SectionHeader title="Таблици и показатели" />
      <DataTableToolbar>
        <SearchInput label="Потърсете паралелка" value={search} onChange={value => { setSearch(value); setPage(1) }} />
        <FilterPanel><SelectField label="Места" value={filter} onChange={event => { setFilter(event.target.value); setPage(1) }} options={[{ value: '', label: 'Всички' }, { value: '8', label: 'Поне 8' }]} /></FilterPanel>
      </DataTableToolbar>
      <DataTable label="Примерни паралелки" rows={rows.slice(page - 1, page)} sort={sort} onSort={setSort} rowId={row => row.name} columns={[
        { id: 'name', title: 'Паралелка', render: row => row.name }, { id: 'room', title: 'Места', sortable: true, render: row => row.room },
      ]} />
      <Pagination page={page} total={rows.length} pageSize={1} onPage={setPage} />
      <div role="img" aria-label="Примерни места по паралелки. Математика 12, Езици 8, Изкуства 5." className="h-52">
        <ResponsiveContainer width="100%" height="100%"><BarChart data={samples} accessibilityLayer={false}><CartesianGrid vertical={false} /><XAxis dataKey="name" /><YAxis allowDecimals={false} /><Bar dataKey="room" fill="#1c624f" /></BarChart></ResponsiveContainer>
      </div>
      <StatisticsCard label="Места в примера" value={samples.reduce((sum, row) => sum + row.room, 0)} />
    </section>
    <section className="surface">
      <SectionHeader title="Желания и класиране" />
      <DndContext sensors={sensors} accessibility={{
        screenReaderInstructions: { draggable: 'Натиснете интервал за захващане. Използвайте стрелките и натиснете интервал за поставяне или Escape за отказ.' },
        announcements: { onDragStart: ({ active }) => 'Захванато желание ' + active.id, onDragOver: ({ over }) => over ? 'Позиция до ' + over.id : 'Извън списъка', onDragEnd: () => 'Подреждането приключи.', onDragCancel: () => 'Подреждането е отменено.' },
      }} onDragEnd={({ active, over }) => { if (over && active.id !== over.id) setOrder(current => arrayMove(current, current.indexOf(String(active.id)), current.indexOf(String(over.id)))) }}>
        <SortableContext items={order}><ol>{order.map(name => <SortableRow name={name} key={name} />)}</ol></SortableContext>
      </DndContext>
      <StepIndicator steps={['Подаване', 'Преглед', 'Резултат']} active={1} />
      <Timeline items={[{ id: 'submit', title: 'Заявлението е подадено', time: '2027-01-02T10:00:00Z', label: '2 януари 2027 г.' }]} />
      <StatusBadge status="UnderReview" /><CapacityIndicator assigned={7} capacity={12} />
      <ScoreBreakdown total={160} rows={[{ label: 'Математика', coefficient: 2, contribution: 160 }]} />
    </section>
    <SkeletonLoader /><ErrorState error={new Error()} retry={() => toast.info('Проверката е повторена.')} /><EmptyState title="Няма открити записи" />
  </main>
}
