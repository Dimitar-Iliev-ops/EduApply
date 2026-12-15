import { expect, test } from '@playwright/test'

test('recovery forms validate, toggle passwords and keep delivery wording conditional', async ({ page }) => {
  const posted: string[] = []
  await page.route('**/api/auth/**', route => {
    const path = new URL(route.request().url()).pathname
    if (path.endsWith('/csrf')) return route.fulfill({ json: { requestToken: 'test-csrf' } })
    if (path.endsWith('/refresh')) return route.fulfill({ status: 401, json: {} })
    if (route.request().method() === 'POST') posted.push(path)
    if (path.endsWith('/forgot-password')) return route.fulfill({ status: 202, json: { message: 'Accepted' } })
    if (path.endsWith('/reset-password')) return route.fulfill({ status: 204 })
    return route.fulfill({ status: 404 })
  })
  await page.goto('/forgot-password')
  await page.getByRole('button', { name: 'Заявка за възстановяване' }).click()
  await expect(page.getByRole('alert')).toBeVisible()
  expect(posted).toEqual([])
  await page.getByLabel('Имейл', { exact: true }).fill('synthetic@example.test')
  await page.getByRole('button', { name: 'Заявка за възстановяване' }).click()
  await expect(page.getByRole('status')).toContainText('изпращането е настроено')
  await page.getByRole('link', { name: 'Въвеждане на код' }).click()
  await page.getByLabel('Имейл', { exact: true }).fill('synthetic@example.test')
  await page.getByLabel('Еднократен код', { exact: true }).fill('synthetic-code')
  await page.getByLabel('Нова парола', { exact: true }).fill('Synthetic!aA12345')
  await page.getByRole('button', { name: 'Показване на паролата' }).first().click()
  await expect(page.getByLabel('Нова парола', { exact: true })).toHaveAttribute('type', 'text')
  await page.getByLabel('Повторете новата парола', { exact: true }).fill('different')
  await page.getByRole('button', { name: 'Промяна на паролата' }).click()
  await expect(page.getByText('Паролите не съвпадат.')).toBeVisible()
  await page.getByLabel('Повторете новата парола', { exact: true }).fill('Synthetic!aA12345')
  await page.getByRole('button', { name: 'Промяна на паролата' }).click()
  await expect(page.getByRole('status')).toContainText('Паролата е променена')
  expect(posted).toEqual(['/api/auth/forgot-password', '/api/auth/reset-password'])
})

test('public catalog errors offer a working retry and schools/programs navigation', async ({ page }) => {
  let failed = true
  await page.route('**/api/**', route => {
    const path = new URL(route.request().url()).pathname
    if (path.includes('/auth/')) return route.fulfill({ status: path.endsWith('/csrf') ? 200 : 401, json: { requestToken: 'test-csrf' } })
    if (path.endsWith('/campaigns') && failed) { return route.fulfill({ status: 503, json: { code: 'temporarily_unavailable' } }) }
    return route.fulfill({ json: { items: [], totalCount: 0, page: 1, pageSize: 100 } })
  })
  await page.goto('/campaigns')
  await expect(page.getByRole('alert')).toBeVisible()
  failed = false
  await page.getByRole('button', { name: 'Опитайте отново' }).click()
  await expect(page.getByText('Няма открити кампании')).toBeVisible()
  await page.goto('/programs')
  await expect(page.getByRole('heading', { name: 'Училища и програми' })).toBeVisible()
  await expect(page.getByText('Няма открити програми')).toBeVisible()
})
