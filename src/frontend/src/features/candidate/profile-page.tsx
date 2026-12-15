import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from 'sonner'
import { PageHeader } from '@/components/common/headers'
import { SkeletonLoader, ErrorState } from '@/components/common/states'
import { FormField } from '@/components/forms/fields'
import { Button } from '@/components/ui/button'
import { ownProfile, updateProfile } from './api'
import { profileInput, type CandidateProfile } from './contracts'
import { UnsavedChanges, useCandidateSubject } from './shared'

export function ProfileForm({ profile }: { profile: CandidateProfile }) {
  const subject = useCandidateSubject()
  const client = useQueryClient()
  const form = useForm<z.infer<typeof profileInput>>({ resolver: zodResolver(profileInput), defaultValues: {
    dateOfBirth: profile.dateOfBirth ?? '', city: profile.city, addressLine: profile.addressLine,
  } })
  const save = useMutation({ mutationFn: (values: z.infer<typeof profileInput>) => updateProfile({ ...values, rowVersion: profile.rowVersion }),
    onSuccess: data => { client.setQueryData(ownProfile(subject).queryKey, data); form.reset({ dateOfBirth: data.dateOfBirth ?? '', city: data.city, addressLine: data.addressLine }); toast.success('Профилът е запазен.') },
  })
  return <form className="surface candidate-panel" noValidate onSubmit={form.handleSubmit(values => save.mutate(values))}>
    <UnsavedChanges dirty={form.formState.isDirty} />
    <h2>Лична информация</h2><p className="muted">Името и контактите са данни от Вашия потребителски профил.</p>
    <dl className="profile-identity"><div><dt>Имена</dt><dd>{profile.firstName} {profile.lastName}</dd></div><div><dt>Имейл</dt><dd>{profile.email}</dd></div><div><dt>Телефон</dt><dd>{profile.phoneNumber || 'Не е посочен'}</dd></div></dl>
    <div className="form-grid">{([
      ['dateOfBirth', 'Дата на раждане', 'date'], ['city', 'Населено място', 'text'], ['addressLine', 'Адрес', 'text'],
    ] as const).map(([field, label, type]) => <FormField key={field} id={field} label={label} error={form.formState.errors[field]?.message}>
      <input id={field} type={type} className="control" required autoComplete={field === 'dateOfBirth' ? 'bday' : field === 'city' ? 'address-level2' : 'street-address'}
        {...form.register(field)} aria-invalid={Boolean(form.formState.errors[field])} aria-describedby={form.formState.errors[field] ? field + '-error' : undefined} />
    </FormField>)}</div>
    {save.isError && <ErrorState error={save.error} />}
    <div className="actions"><Button disabled={save.isPending || !form.formState.isDirty} type="submit">{save.isPending ? 'Запазване…' : 'Запазване на профила'}</Button>
      <span className="muted" role="status">{form.formState.isDirty ? 'Имате незапазени промени' : 'Всички промени са запазени'}</span></div>
  </form>
}
export function ProfilePage() {
  const subject = useCandidateSubject()
  const profile = useQuery(ownProfile(subject))
  return <><PageHeader title="Моят профил" description="Попълнете данните, необходими за кандидатстването." />
    {profile.isError ? <ErrorState error={profile.error} retry={() => void profile.refetch()} /> : !profile.data ? <SkeletonLoader /> : <ProfileForm key={profile.data.rowVersion} profile={profile.data} />}</>
}
