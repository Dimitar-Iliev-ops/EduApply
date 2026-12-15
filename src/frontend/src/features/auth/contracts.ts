import { z } from 'zod'

export const roleSchema = z.enum(['Candidate', 'CommissionMember', 'Administrator'])
export type Role = z.infer<typeof roleSchema>
export const userSchema = z.object({
  id: z.string(), firstName: z.string(), lastName: z.string(), email: z.string(),
  roles: z.array(roleSchema), isActive: z.boolean(), registrationCompleted: z.boolean(),
})
export const accessSchema = z.object({
  accessToken: z.string().min(1), expiresUtc: z.iso.datetime({ offset: true }), user: userSchema,
})
export type User = z.infer<typeof userSchema>
export const roleLabels: Record<Role, string> = {
  Candidate: 'Кандидат', CommissionMember: 'Член на комисия', Administrator: 'Администратор',
}
export const roleHomes: Record<Role, string> = {
  Candidate: '/candidate', CommissionMember: '/commission', Administrator: '/admin',
}
export function homeFor(user: User) {
  const role = user.roles[0]
  return role ? roleHomes[role] : '/forbidden'
}
export const email = z.email('Въведете валиден имейл.').max(254, 'Имейлът трябва да е до 254 знака.')
export const password = z.string().min(12, 'Използвайте поне 12 знака.').max(128, 'Паролата трябва да е до 128 знака.')
  .regex(/[A-Z]/, 'Добавете главна латинска буква.')
  .regex(/[a-z]/, 'Добавете малка латинска буква.')
  .regex(/[0-9]/, 'Добавете цифра.')
  .regex(/[^a-zA-Z0-9]/, 'Добавете специален знак.')
export const loginSchema = z.object({ email, password: z.string().min(1, 'Въведете парола.').max(128, 'Паролата трябва да е до 128 знака.') })
export const registerSchema = z.object({
  firstName: z.string().trim().min(1, 'Въведете име.').max(70, 'Допустими са до 70 знака.'),
  lastName: z.string().trim().min(1, 'Въведете фамилия.').max(70, 'Допустими са до 70 знака.'),
  email, password, confirmPassword: z.string(),
}).refine(data => data.password === data.confirmPassword, { path: ['confirmPassword'], message: 'Паролите не съвпадат.' })
export type Login = z.infer<typeof loginSchema>
export type Registration = z.infer<typeof registerSchema>
