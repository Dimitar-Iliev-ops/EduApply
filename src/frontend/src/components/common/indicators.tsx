import type { ReactNode } from 'react'
import { formatNumber } from '@/lib/format'

const statuses: Record<string, [string, string]> = {
  Draft: ['Чернова', 'neutral'], Submitted: ['Подадено', 'info'], UnderReview: ['В преглед', 'warning'],
  ReturnedForCorrection: ['За корекция', 'warning'], Approved: ['Одобрено', 'success'],
  Running: ['Изпълнява се', 'info'], Pending: ['В изчакване', 'neutral'], Completed: ['Завършено', 'success'],
  Published: ['Публикувано', 'success'], Failed: ['Неуспешно', 'danger'],
}
export function StatusBadge({ status, label, tone }: { status?: string; label?: string; tone?: string }) {
  const [text, color] = statuses[status ?? ''] ?? ['Неизвестен статус', 'neutral']
  return <span className={'badge badge-' + (tone ?? color)}>{label ?? text}</span>
}
export function StatisticsCard({ label, value, icon }: { label: string; value: number; icon?: ReactNode }) {
  return <div className="surface statistic">{icon}<strong>{formatNumber(value)}</strong><span>{label}</span></div>
}
export function ProgressIndicator({ label, value, max }: { label: string; value: number; max: number }) {
  return <label className="progress-label">{label}<progress value={value} max={Math.max(1, max)} /></label>
}
export function CapacityIndicator({ assigned, capacity }: { assigned: number; capacity: number }) {
  return <ProgressIndicator label={`${formatNumber(assigned)} от ${formatNumber(capacity)} заети места`} value={assigned} max={capacity} />
}
export function StepIndicator({ steps, active }: { steps: string[]; active: number }) {
  return <ol className="steps">{steps.map((step, index) => <li key={step} aria-current={index === active ? 'step' : undefined}><span>{index + 1}</span>{step}</li>)}</ol>
}
export function Timeline({ items }: { items: { id: string; title: string; time: string; label: string; detail?: string }[] }) {
  return <ol className="timeline">{items.map(item => <li key={item.id}><strong>{item.title}</strong><time dateTime={item.time}>{item.label}</time>{item.detail && <p>{item.detail}</p>}</li>)}</ol>
}
export function ScoreBreakdown({ total, rows }: { total: number | null; rows: { label: string; coefficient: number; contribution: number | null }[] }) {
  return <section aria-label="Разбивка на бала">
    <dl>{rows.map(row => <div className="split breakdown" key={row.label}><dt>{row.label} × {formatNumber(row.coefficient)}</dt><dd>{row.contribution === null ? 'Няма резултат' : formatNumber(row.contribution)}</dd></div>)}</dl>
    <p className="split"><strong>Общ бал</strong><strong>{total === null ? 'Не е изчислен' : formatNumber(total)}</strong></p>
  </section>
}
