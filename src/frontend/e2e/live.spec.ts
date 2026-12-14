import { expect, test } from '@playwright/test'
import { randomUUID } from 'node:crypto'
import { readFileSync } from 'node:fs'

test('real candidate registration, memory session, serialized cross-tab restore and logout', async ({ page, context }) => {
  const email = 'phase10-' + randomUUID() + '@example.test'
  const password = 'Synthetic!aA1-' + randomUUID()
  const exceptions: string[] = []
  page.on('pageerror', error => exceptions.push(error.message))
  await page.goto('/register')
  await page.getByLabel('Име', { exact: true }).fill('Синтетичен')
  await page.getByLabel('Фамилия', { exact: true }).fill('Кандидат')
  await page.getByLabel('Имейл', { exact: true }).fill(email)
  await page.getByLabel('Парола', { exact: true }).fill(password)
  await page.getByLabel('Повторете паролата').fill(password)
  await page.getByRole('button', { name: 'Създаване на профил' }).click()
  await expect(page).toHaveURL(/\/login$/)
  await page.getByLabel('Имейл', { exact: true }).fill(email)
  await page.getByLabel('Парола', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Вход', exact: true }).click()
  await expect(page).toHaveURL(/\/candidate$/)
  await expect(page.getByText('Все още нямате заявления')).toBeVisible()
  expect(await page.evaluate(() => [localStorage.length, sessionStorage.length])).toEqual([0, 0])
  const cookies = await context.cookies()
  expect(cookies.find(cookie => cookie.name === '__Host-EduApply.Refresh')).toMatchObject({ secure: true, httpOnly: true, sameSite: 'Strict' })
  await page.goto('/admin')
  await expect(page.getByRole('heading', { name: 'Достъпът е ограничен' })).toBeVisible()
  const sibling = await context.newPage()
  await Promise.all([page.goto('/candidate'), sibling.goto('/candidate')])
  await expect(page.getByText('Все още нямате заявления')).toBeVisible()
  await expect(sibling.getByText('Все още нямате заявления')).toBeVisible()
  for (const width of [375, 768, 1024, 1440]) {
    await page.setViewportSize({ width, height: 900 })
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBe(width)
  }
  await page.setViewportSize({ width: 375, height: 850 })
  await page.screenshot({ path: '../../.local/phase10/screenshots/candidate-375.png', mask: [page.locator('.account-trigger')], maskColor: '#e8f2eb' })
  await page.getByRole('button', { name: 'Отваряне на навигацията' }).click()
  await expect(page.getByRole('dialog')).toBeVisible()
  await page.keyboard.press('Escape')
  await expect(page.getByRole('dialog')).toHaveCount(0)
  await page.getByRole('button', { name: 'Меню на профила' }).click()
  await page.getByRole('menuitem', { name: 'Изход' }).click()
  await expect(page).toHaveURL(/\/login$/)
  await expect(sibling).toHaveURL(/\/login$/)
  expect((await context.cookies()).find(cookie => cookie.name === '__Host-EduApply.Refresh')).toBeUndefined()
  expect(exceptions).toEqual([])
})

test('real administrator dashboard and authorized commission workspace', async ({ page }) => {
  const admin = JSON.parse(readFileSync('../../.local/security/phase06-smoke-admin.json', 'utf8')) as { email: string; password: string }
  await page.goto('/login')
  await page.getByLabel('Имейл', { exact: true }).fill(admin.email)
  await page.getByLabel('Парола', { exact: true }).fill(admin.password)
  const loginResponse = page.waitForResponse(response => response.url().endsWith('/api/auth/login') && response.request().method() === 'POST')
  await page.getByRole('button', { name: 'Вход', exact: true }).click()
  const login = await loginResponse
  expect(login.status()).toBe(200)
  const { accessToken } = await login.json()
  await expect(page).toHaveURL(/\/admin$/)
  await expect(page.getByText('Записи за класиране')).toBeVisible()
  for (const width of [375, 768, 1024, 1440]) {
    await page.setViewportSize({ width, height: 900 })
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBe(width)
  }
  await page.getByRole('button', { name: 'Свиване на навигацията' }).click()
  await expect(page.getByRole('button', { name: 'Разгъване на навигацията' })).toBeVisible()
  await page.getByRole('button', { name: 'Разгъване на навигацията' }).click()
  // Provision an isolated synthetic staff account through the real Identity API.
  const email = 'phase10-review-' + randomUUID() + '@example.test'
  const password = 'Synthetic!aA1-' + randomUUID()
  const status = await page.evaluate(async ({ accessToken, email, password }) => {
    const created = await fetch('/api/admin/users/commission', { method: 'POST', headers: { Authorization: 'Bearer ' + accessToken, 'Content-Type': 'application/json' }, body: JSON.stringify({ email, password, firstName: 'Синтетичен', lastName: 'Рецензент' }) })
    return created.status
  }, { accessToken, email, password })
  expect(status).toBe(201)
  await page.getByRole('button', { name: 'Меню на профила' }).click()
  await page.getByRole('menuitem', { name: 'Изход' }).click()
  await page.getByLabel('Имейл', { exact: true }).fill(email)
  await page.getByLabel('Парола', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Вход', exact: true }).click()
  await expect(page).toHaveURL(/\/commission$/)
  await expect(page.getByText('Очакват преглед')).toBeVisible()
  for (const width of [375, 768, 1024, 1440]) {
    await page.setViewportSize({ width, height: 900 })
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBe(width)
  }
  await expect(page.getByText('Излязохте от профила си.')).toHaveCount(0, { timeout: 8000 })
  await page.screenshot({ path: '../../.local/phase10/screenshots/commission-1440.png', mask: [page.locator('.account-trigger'), page.locator('.statistic strong')], maskColor: '#e8f2eb' })
})


test('real operational catalog through the same-origin HTTPS gateway', async ({ page }) => {
  const errors: string[] = []
  page.on('pageerror', error => errors.push(error.message))
  const campaigns = page.waitForResponse(response => response.url().includes('/api/v1/admission/campaigns?'))
  await page.goto('/campaigns')
  expect((await campaigns).status()).toBe(200)
  await expect(page.getByRole('heading', { name: 'Кампании за прием' })).toBeVisible()
  const result = page.getByRole('link', { name: /^Преглед на / }).first()
  await expect(result.or(page.getByText('Няма открити кампании'))).toBeVisible()
  if (await result.isVisible()) {
    await result.click()
    await expect(page.getByRole('heading', { name: 'Срокове за кандидатстване' })).toBeVisible()
    await expect(page.getByRole('table', { name: 'Паралелки' }).or(page.getByText('Няма обявени паралелки'))).toBeVisible()
  }
  expect(errors).toEqual([])
})
