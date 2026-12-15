import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router'
import { z } from 'zod'
import { roleLabels, userSchema } from '@/features/auth/contracts'
import { PasswordField } from '@/features/auth/password-field'
import { PageHeader } from '@/components/common/headers'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { ConfirmationDialog } from '@/components/ui/confirmation-dialog'
import { DataTable, Pagination } from '@/components/tables/data-table'
import { useAdmin, useAdminQuery, useAdminWrite, writeAdmin } from './api'

const usersSchema = z.object({ items: z.array(userSchema), total: z.number(), page: z.number(), pageSize: z.number() })
const roles = ['Candidate', 'CommissionMember', 'Administrator'] as const
const accountPath = '/admin/users'

export function UserList({ commission = false }: { commission?: boolean }) {
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const filter = new URLSearchParams({ ...Object.fromEntries(params), page: String(page), pageSize: '15' })
  if (commission) filter.set('role', 'CommissionMember')
  const query = useQuery(useAdminQuery(accountPath + '?' + filter, usersSchema))
  function update(key: string, value: string) {
    const next = new URLSearchParams(params)
    if (key !== 'page') next.delete('page')
    if (value) next.set(key, value)
    else next.delete(key)
    setParams(next)
  }
  return <>
    <PageHeader title={commission ? 'Комисии' : 'Потребители'} description="Роли и достъп на потребителските профили.">
      <Button asChild><Link to="/admin/commissions/new">Нов член на комисия</Link></Button>
    </PageHeader>
    <section className="surface candidate-panel form-grid">
      <form className="commission-search" key={params.get('search') ?? ''} onSubmit={event => {
        event.preventDefault()
        update('search', String(new FormData(event.currentTarget).get('search') ?? '').trim())
      }}><label className="field">Имейл<input className="control" type="search" name="search" maxLength={254} defaultValue={params.get('search') ?? ''} /></label>
        <Button type="submit" variant="outline">Търси</Button>
      </form>
      {!commission && <label className="field">Роля<select className="control" value={params.get('role') ?? ''} onChange={event => update('role', event.target.value)}>
        <option value="">Всички</option>{roles.map(role => <option value={role} key={role}>{roleLabels[role]}</option>)}
      </select></label>}
      <label className="field">Активност<select className="control" value={params.get('active') ?? ''} onChange={event => update('active', event.target.value)}>
        <option value="">Всички</option><option value="true">Активни</option><option value="false">Неактивни</option></select></label>
      <Button variant="quiet" onClick={() => setParams({})}>Изчисти</Button>
    </section>
    {query.isError ? <ErrorState error={query.error} retry={() => void query.refetch()} /> : !query.data ? <SkeletonLoader /> : <>
      {!query.data.items.length ? <EmptyState title="Няма потребители по тези филтри" /> : <DataTable label="Потребители" rows={query.data.items} rowId={row => row.id} columns={[
        { id: 'name', title: 'Име', render: row => <Link to={accountPath + '/' + encodeURIComponent(row.id)}>{row.firstName} {row.lastName}</Link> },
        { id: 'email', title: 'Имейл', render: row => row.email },
        { id: 'role', title: 'Роля', render: row => row.roles.map(role => roleLabels[role]).join(', ') },
        { id: 'active', title: 'Активност', render: row => <span className={'badge ' + (row.isActive ? 'badge-success' : 'badge-neutral')}>{row.isActive ? 'Активен' : 'Неактивен'}</span> },
      ]} />}
      <Pagination page={page} pageSize={query.data.pageSize} total={query.data.total} onPage={value => update('page', String(value))} />
    </>}
  </>
}

export function UserDetail() {
  const id = useParams().id ?? ''
  const query = useQuery(useAdminQuery(accountPath + '/' + encodeURIComponent(id), userSchema, !!id))
  const status = useAdminWrite((isActive: boolean) => writeAdmin(accountPath + '/' + encodeURIComponent(id) + '/status', 'PUT', { isActive }, z.undefined()), 'Достъпът е обновен.')
  const role = useAdminWrite((next: string) => writeAdmin(accountPath + '/' + encodeURIComponent(id) + '/role', 'PUT', { role: next }, z.undefined()), 'Ролята е обновена.')
  if (query.isError) return <ErrorState error={query.error} retry={() => void query.refetch()} />
  if (!query.data) return <SkeletonLoader />
  const user = query.data
  const next = user.roles.includes('Administrator') ? 'CommissionMember' : 'Administrator'
  const action = user.isActive ? 'Деактивирай' : 'Активирай'
  const pending = status.isPending || role.isPending
  return <>
    <PageHeader title={user.firstName + ' ' + user.lastName} description={user.email}><Button asChild variant="outline"><Link to={accountPath}>Към потребителите</Link></Button></PageHeader>
    <section className="surface candidate-panel">
      <dl className="profile-identity"><div><dt>Роли</dt><dd>{user.roles.map(item => roleLabels[item]).join(', ')}</dd></div>
        <div><dt>Достъп</dt><dd>{user.isActive ? 'Активен' : 'Неактивен'}</dd></div></dl>
      <div className="actions">
        <ConfirmationDialog trigger={<Button variant="outline" disabled={pending}>{action}</Button>} title={action + ' акаунта?'}
          description="Промяната прекратява текущите сесии на потребителя." confirm={action} onConfirm={() => status.mutate(!user.isActive)} />
        {!user.roles.includes('Candidate') && <ConfirmationDialog trigger={<Button disabled={pending}>Смени ролята</Button>}
          title={'Нова роля: ' + roleLabels[next]} description="Промяната заменя текущата роля и прекратява активните сесии."
          confirm="Промени ролята" onConfirm={() => role.mutate(next)} />}
      </div>
      {(status.isError || role.isError) && <ErrorState error={status.error ?? role.error} retry={() => void query.refetch()} />}
    </section>
  </>
}

export function CreateCommission() {
  const navigate = useNavigate()
  const [message, setMessage] = useState('')
  const save = useAdminWrite((body: Record<string, string>) => writeAdmin(accountPath + '/commission', 'POST', body, userSchema), 'Акаунтът е създаден.',
    result => navigate(accountPath + '/' + encodeURIComponent(result.id)))
  return <>
    <PageHeader title="Нов член на комисия" />
    <form className="surface candidate-panel" onSubmit={event => {
      event.preventDefault()
      if (save.isPending) return
      const data = Object.fromEntries([...new FormData(event.currentTarget)].map(([key, value]) => [key, String(value)]))
      if (data.password.length < 12 || !/[A-Z]/.test(data.password) || !/[a-z]/.test(data.password) || !/[0-9]/.test(data.password) || !/[^A-Za-z0-9]/.test(data.password)) {
        setMessage('Паролата трябва да съдържа поне 12 знака, главна и малка латинска буква, цифра и специален знак.')
        return
      }
      setMessage('')
      save.mutate(data)
    }}>
      <div className="form-grid">
        <label className="field">Име *<input className="control" name="firstName" required maxLength={70} /></label>
        <label className="field">Фамилия *<input className="control" name="lastName" required maxLength={70} /></label>
        <label className="field">Имейл *<input className="control" name="email" type="email" required maxLength={254} /></label>
        <label className="field">Начална парола *<PasswordField name="password" required minLength={12} maxLength={128} autoComplete="new-password" /></label>
      </div>
      {message && <p role="alert" className="field-error">{message}</p>}
      {save.isError && <ErrorState error={save.error} />}
      <div className="actions"><Button disabled={save.isPending} type="submit">{save.isPending ? 'Създаване…' : 'Създай акаунт'}</Button>
        <Button asChild variant="outline"><Link to="/admin/commissions">Отказ</Link></Button></div>
    </form>
  </>
}

export function AdminProfile() {
  const user = useAdmin()
  return <><PageHeader title="Профил" /><section className="surface candidate-panel">
    <dl className="profile-identity"><div><dt>Име</dt><dd>{user?.firstName} {user?.lastName}</dd></div>
      <div><dt>Имейл</dt><dd>{user?.email}</dd></div><div><dt>Роля</dt><dd>Администратор</dd></div></dl>
    <Button asChild variant="outline"><Link to="/forgot-password">Възстановяване на парола</Link></Button>
  </section></>
}
