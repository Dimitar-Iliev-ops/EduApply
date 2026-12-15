import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation } from '@tanstack/react-query'
import { useForm, type FieldValues, type Path, type UseFormSetError } from 'react-hook-form'
import { Link, Navigate, useLocation, useNavigate } from 'react-router'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { FormField } from '@/components/forms/fields'
import { useSession } from '@/hooks/use-session'
import { ApiError, errorMessage } from '@/services/gateway'
import { homeFor, loginSchema, registerSchema, roleHomes, type Login, type Registration, type User } from './contracts'
import { session } from './session'
import { PasswordField } from './password-field'

export function returnPath(user: User, candidate: unknown) {
  if (typeof candidate !== 'string' || /[\\%\s]/.test(candidate) || [...candidate].some(character => character.charCodeAt(0) < 32)) return homeFor(user)
  const path = candidate.split(/[?#]/)[0]
  return user.roles.some(role => path === roleHomes[role] || path.startsWith(roleHomes[role] + '/'))
    && !path.split('/').some(segment => segment === '..' || segment === '.') ? candidate : homeFor(user)
}

function mapFields<T extends FieldValues>(error: unknown, fields: readonly Path<T>[], setError: UseFormSetError<T>) {
  if (!(error instanceof ApiError)) return
  const keys = new Set(Object.keys(error.fields).map(key => key.replace(/^\$\.?/, '').toLowerCase()))
  for (const field of fields) if (keys.has(field.toLowerCase())) {
    setError(field, { type: 'server', message: 'Проверете тази стойност.' })
  }
}

function LoginForm() {
  const location = useLocation()
  const navigate = useNavigate()
  const form = useForm<Login>({ resolver: zodResolver(loginSchema), defaultValues: { email: '', password: '' } })
  const mutation = useMutation({ mutationFn: session.login, onSuccess: () => {
    const current = session.state()
    if (current.kind === 'authenticated') navigate(returnPath(current.user, location.state?.from), { replace: true })
  }, onError: error => mapFields(error, ['email', 'password'], form.setError) })

  return <form className="form" noValidate onSubmit={form.handleSubmit(values => mutation.mutate(values))}>
    {mutation.isError && <p role="alert" className="form-alert">{errorMessage(mutation.error)}</p>}
    <FormField id="email" label="Имейл" error={form.formState.errors.email?.message}>
      <input className="control" id="email" type="email" autoComplete="username" aria-invalid={Boolean(form.formState.errors.email)} aria-describedby={form.formState.errors.email ? 'email-error' : undefined} {...form.register('email')} />
    </FormField>
    <FormField id="password" label="Парола" error={form.formState.errors.password?.message}>
      <PasswordField id="password" autoComplete="current-password" aria-invalid={Boolean(form.formState.errors.password)} aria-describedby={form.formState.errors.password ? 'password-error' : undefined} {...form.register('password')} />
    </FormField>
    <Button type="submit" disabled={mutation.isPending}>{mutation.isPending ? 'Влизане…' : 'Вход'}</Button>
    <Link to="/forgot-password">Забравена парола?</Link>
  </form>
}

const registrationFields = [
  ['firstName', 'Име', 'text', 'given-name'], ['lastName', 'Фамилия', 'text', 'family-name'],
  ['email', 'Имейл', 'email', 'email'], ['password', 'Парола', 'password', 'new-password'],
  ['confirmPassword', 'Повторете паролата', 'password', 'new-password'],
] as const

function RegistrationForm() {
  const navigate = useNavigate()
  const form = useForm<Registration>({ resolver: zodResolver(registerSchema) })
  const mutation = useMutation({ mutationFn: session.register, onSuccess: () => {
    navigate('/login', { replace: true }); toast.success('Профилът е създаден. Влезте с вашия имейл и парола.')
  }, onError: error => mapFields(error, registrationFields.map(field => field[0]), form.setError) })
  return <form className="form" noValidate onSubmit={form.handleSubmit(values => mutation.mutate(values))}>
    {mutation.isError && <p role="alert" className="form-alert">{errorMessage(mutation.error)}</p>}
    {registrationFields.map(([name, label, type, autoComplete]) => {
      const error = form.formState.errors[name]?.message
      const hint = name === 'password' ? 'Поне 12 знака с главна и малка латинска буква, цифра и специален знак.' : undefined
      return <FormField key={name} id={name} label={label} error={error} hint={hint}>
        {type === 'password' ? <PasswordField id={name} autoComplete={autoComplete} aria-invalid={Boolean(error)} aria-describedby={[hint && name + '-hint', error && name + '-error'].filter(Boolean).join(' ') || undefined} {...form.register(name)} /> :
          <input className="control" id={name} type={type} autoComplete={autoComplete} aria-invalid={Boolean(error)} aria-describedby={error ? name + '-error' : undefined} {...form.register(name)} />}
      </FormField>
    })}
    <Button type="submit" disabled={mutation.isPending}>{mutation.isPending ? 'Създаване…' : 'Създаване на профил'}</Button>
  </form>
}

export function AuthPage({ register = false }: { register?: boolean }) {
  const account = useSession()
  const location = useLocation()
  const secure = window.location.protocol === 'https:'
  if (account.kind === 'authenticated') return <Navigate to={returnPath(account.user, location.state?.from)} replace />
  return <section className="auth-card surface">
    <h1>{register ? 'Кандидатски профил' : 'Вход в EduApply'}</h1>
    <p className="muted">{register ? 'Създайте профил, за да кандидатствате онлайн.' : 'Въведете имейла и паролата за своя профил.'}</p>
    {account.kind === 'expired' && <p role="status" className="form-alert">Сесията приключи. Влезте отново.</p>}
    {!secure && <p className="form-alert">За вход е необходима защитена HTTPS връзка. {window.location.port === '5173' && <a href={'https://localhost:5174' + location.pathname}>Към защитената версия</a>}</p>}
    {secure && account.kind === 'loading' && <p role="status">Проверка на сесията…</p>}
    {secure && account.kind !== 'loading' && (register ? <RegistrationForm /> : <LoginForm />)}
    <p className="auth-switch">{register ? 'Имате профил? ' : 'Нямате профил? '}<Link to={register ? '/login' : '/register'}>{register ? 'Вход' : 'Регистрация'}</Link></p>
  </section>
}
