import { useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router'
import { useSession } from '@/hooks/use-session'
import { scopeQuery } from './api'
import { SelectField } from '@/components/forms/fields'
import { ErrorState } from '@/components/common/states'

export const statuses = [
  ['Submitted', 'Подадено'], ['UnderReview', 'В преглед'], ['Approved', 'Одобрено'], ['ReturnedForCorrection', 'За корекция'],
] as const
const positive = (value: string | null) => value && /^[1-9]\d{0,9}$/.test(value) && Number(value) <= 2147483647 ? value : ''
export function scopeParams(params: URLSearchParams) {
  const values = new URLSearchParams()
  for (const key of ['campaignId', 'stageId']) {
    const value = positive(params.get(key))
    if (value) values.set(key, value)
  }
  return values
}
export function useFilters() {
  const [params, setParams] = useSearchParams()
  function update(values: Record<string, string>, replace = false) {
    const next = new URLSearchParams(params)
    if (!('page' in values)) next.delete('page')
    for (const [key, value] of Object.entries(values)) {
      if (value) next.set(key, value)
      else next.delete(key)
    }
    setParams(next, { replace })
  }
  return { params, update, clear: () => setParams({}) }
}
export function ScopeFields({ params, update }: Pick<ReturnType<typeof useFilters>, 'params' | 'update'>) {
  const session = useSession()
  const subject = session.kind === 'authenticated' ? session.user.id : ''
  const campaigns = useQuery({ ...scopeQuery(subject), enabled: !!subject })
  const scope = scopeParams(params)
  const campaign = scope.get('campaignId') ?? ''
  const stage = scope.get('stageId') ?? ''
  const rows = campaigns.data ?? []
  const options = [...new Map(rows.map(row => [row.campaignId, { id: row.campaignId, name: row.campaignName }])).values()]
  const stages = rows.filter(row => String(row.campaignId) === campaign).map(row => ({ id: row.stageId, name: row.stageName }))
  return <>
    <SelectField label="Кампания" value={campaign} onChange={event => update({ campaignId: event.target.value, stageId: '' })}
      options={[{ value: '', label: 'Всички кампании' }, ...(campaign && !options.some(item => String(item.id) === campaign) ? [{ value: campaign, label: 'Кампания № ' + campaign }] : []), ...options.map(item => ({ value: String(item.id), label: item.name }))]} />
    <SelectField label="Етап" value={stage} disabled={!campaign} onChange={event => update({ stageId: event.target.value })}
      options={[{ value: '', label: 'Всички етапи' }, ...(stage && !stages.some(item => String(item.id) === stage) ? [{ value: stage, label: 'Етап № ' + stage }] : []), ...stages.map(item => ({ value: String(item.id), label: item.name }))]} />
    {campaigns.isError && <ErrorState error={campaigns.error} retry={() => void campaigns.refetch()} />}
  </>
}
