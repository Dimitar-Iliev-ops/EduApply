import { z } from 'zod'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { useMutation } from '@tanstack/react-query'
import { Link } from 'react-router'
import { FormField } from '@/components/forms/fields'
import { Button } from '@/components/ui/button'
import { errorMessage } from '@/services/gateway'
import { session } from './session'
import { email, password } from './contracts'
import { PasswordField } from './password-field'

const forgot = z.object({ email })
const reset = z.object({
  email, token: z.string().trim().min(1, 'Въведете кода.').max(4096, 'Проверете кода.'),
  newPassword: password, confirmPassword: z.string(),
}).refine(value => value.newPassword === value.confirmPassword, { path: ['confirmPassword'], message: 'Паролите не съвпадат.' })

function ForgotForm() {
  const form = useForm<z.infer<typeof forgot>>({ resolver: zodResolver(forgot) })
  const operation = useMutation({ mutationFn: ({ email }: z.infer<typeof forgot>) => session.forgotPassword(email) })
  if (operation.isSuccess) return <div className="form"><p role="status">Заявката е приета. Ако профилът отговаря на условията и изпращането е настроено, ще получите инструкции.</p><Button asChild variant="outline"><Link to="/reset-password">Въвеждане на код</Link></Button></div>
  const error = form.formState.errors.email?.message
  return <form className="form" noValidate onSubmit={form.handleSubmit(values => operation.mutate(values))}>
    {operation.isError && <p className="form-alert" role="alert">{errorMessage(operation.error)}</p>}
    <FormField id="recovery-email" label="Имейл" error={error}><input className="control" id="recovery-email" type="email" autoComplete="email" aria-invalid={Boolean(error)} aria-describedby={error ? 'recovery-email-error' : undefined} {...form.register('email')} /></FormField>
    <Button type="submit" disabled={operation.isPending}>{operation.isPending ? 'Изпращане на заявка…' : 'Заявка за възстановяване'}</Button>
    <Link to="/reset-password">Вече имате код?</Link>
  </form>
}

function ResetForm() {
  const form = useForm<z.infer<typeof reset>>({ resolver: zodResolver(reset) })
  const operation = useMutation({ mutationFn: session.resetPassword, onSuccess: () => form.reset() })
  if (operation.isSuccess) return <p className="form" role="status">Паролата е променена. Влезте с новата парола.</p>
  const fields = [
    { name: 'email', title: 'Имейл', complete: 'email' }, { name: 'token', title: 'Еднократен код', complete: 'one-time-code' },
    { name: 'newPassword', title: 'Нова парола', complete: 'new-password' }, { name: 'confirmPassword', title: 'Повторете новата парола', complete: 'new-password' },
  ] as const
  return <form className="form" noValidate onSubmit={form.handleSubmit(values => operation.mutate(values))}>
    {operation.isError && <p className="form-alert" role="alert">Проверете имейла, кода и новата парола. {errorMessage(operation.error)}</p>}
    {fields.map(field => {
      const id = 'reset-' + field.name
      const error = form.formState.errors[field.name]?.message
      const props = { id, autoComplete: field.complete, 'aria-invalid': Boolean(error), 'aria-describedby': error ? id + '-error' : undefined, ...form.register(field.name) }
      return <FormField key={id} id={id} label={field.title} error={error}>
        {field.complete === 'new-password' ? <PasswordField {...props} /> : <input {...props} className="control" type={field.name === 'email' ? 'email' : 'text'} />}
      </FormField>
    })}
    <Button type="submit" disabled={operation.isPending}>{operation.isPending ? 'Запазване…' : 'Промяна на паролата'}</Button>
  </form>
}

export function RecoveryPage({ replace = false }: { replace?: boolean }) {
  return <section className="auth-card surface">
    <h1>{replace ? 'Нова парола' : 'Забравена парола'}</h1>
    <p className="muted">{replace ? 'Въведете еднократния код, получен за вашия профил.' : 'Въведете имейла за вашия профил.'}</p>
    {location.protocol !== 'https:' ? <p className="form-alert">За възстановяване на парола е необходима HTTPS връзка.</p> : (replace ? <ResetForm /> : <ForgotForm />)}
    <p className="auth-switch"><Link to="/login">Към входа</Link></p>
  </section>
}
