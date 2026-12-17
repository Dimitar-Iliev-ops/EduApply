import { expect, type Page } from '@playwright/test'
import { approveInWorkspace, returnInWorkspace } from './commission.ts'

export const integration = process.env.EDUAPPLY_FRONTEND_E2E_INTEGRATION === '1'
export const compose = integration && process.env.EDUAPPLY_FRONTEND_E2E_COMPOSE === '1'
export const acceptanceWidths = [375, 390, 768, 1024, 1280, 1440, 1920]

export function watchFailures(page: Page, failures: string[]) {
  page.setDefaultTimeout(25_000)
  page.setDefaultNavigationTimeout(30_000)
  page.on('pageerror', error => failures.push(error.message))
  page.on('response', response => {
    if (response.status() >= 500) failures.push(response.request().method() + ' ' + new URL(response.url()).pathname + ' ' + response.status())
  })
}

export async function inspectWidths(page: Page, name: string) {
  for (const width of acceptanceWidths) {
    await page.setViewportSize({ width, height: 900 })
    await expect.poll(() => page.evaluate(() => ({
      viewport: innerWidth,
      document: document.documentElement.scrollWidth,
      chartsFit: [...document.querySelectorAll('.admin-chart svg')].every(svg =>
        svg.getBoundingClientRect().width <= (svg.closest('.admin-chart')?.getBoundingClientRect().width ?? 0) + 1),
    }))).toEqual({ viewport: width, document: width, chartsFit: true })
    await page.evaluate(() => { (document.activeElement as HTMLElement | null)?.blur(); window.scrollTo(0, 0) })
    await page.screenshot({ path: '../../.local/phase16/screenshots/' + name + '-' + width + '.png', fullPage: true,
      animations: 'disabled', mask: [page.locator('.account-trigger')], maskColor: '#e8f2eb' })
  }
}

export async function login(page: Page, account: { email: string; password: string }, role: string) {
  await page.goto('/login')
  await page.getByLabel('Имейл', { exact: true }).fill(account.email)
  await page.getByLabel('Парола', { exact: true }).fill(account.password)
  const response = page.waitForResponse(item => item.request().method() === 'POST' && item.url().endsWith('/api/auth/login'))
  await page.getByRole('button', { name: 'Вход', exact: true }).click()
  const successful = await response
  expect(successful.status()).toBe(200)
  expect((await successful.json()).user.roles).toEqual([role])
}

export async function prepareCandidate(page: Page, account: { email: string; password: string }, campaign: number, tag: string) {
  await page.goto('/register')
  await inspectWidths(page, 'registration')
  await page.getByLabel('Име', { exact: true }).fill('Примерен')
  await page.getByLabel('Фамилия', { exact: true }).fill('Кандидат')
  await page.getByLabel('Имейл', { exact: true }).fill(account.email)
  await page.getByLabel('Парола', { exact: true }).fill(account.password)
  await page.getByLabel('Повторете паролата').fill(account.password)
  await page.getByRole('button', { name: 'Създаване на профил' }).click()
  await expect(page).toHaveURL(/\/login$/)
  await login(page, account, 'Candidate')
  await expect(page).toHaveURL(/\/candidate$/)
  await inspectWidths(page, 'candidate-dashboard')
  await page.getByRole('link', { name: 'Моят профил', exact: true }).last().click()
  await page.getByLabel('Дата на раждане').fill('2011-05-10')
  await page.getByLabel('Населено място').fill('София')
  await page.getByLabel('Адрес', { exact: true }).fill('Синтетичен адрес')
  await page.getByRole('button', { name: 'Запазване на профила' }).click()
  await expect(page.getByText('Всички промени са запазени')).toBeVisible()
  await page.getByRole('link', { name: 'Заявления', exact: true }).click()
  await page.getByRole('combobox', { name: 'Кампания', exact: true }).selectOption(String(campaign))
  const created = page.waitForResponse(item => item.request().method() === 'POST' && item.url().endsWith('/api/applications'))
  await page.getByRole('button', { name: 'Създаване на заявление' }).click()
  const response = await created
  expect(response.status()).toBe(201)
  const { application } = await response.json() as { application: { id: number; registrationNumber: number } }
  const editor = '/candidate/applications/' + application.id + '/edit'
  await page.getByRole('link', { name: 'Всички заявления' }).click()
  await expect(page.getByText('Заявление № ' + application.registrationNumber, { exact: true })).toBeVisible()
  await page.goBack()
  await expect(page).toHaveURL(new RegExp(editor + '$'))
  // Change the URL within the active session so this route regression does not use another Identity rate-limit slot.
  await page.evaluate(() => {
    history.replaceState(history.state, '', location.pathname + '?step=2.5')
    window.dispatchEvent(new PopStateEvent('popstate', { state: history.state }))
  })
  await page.getByLabel('Предишно училище').fill('Примерно училище')
  await page.getByRole('button', { name: 'Запазване на данните' }).click()
  await expect(page.getByRole('button', { name: 'Запазване на данните' })).toBeDisabled()
  await inspectWidths(page, 'candidate-wizard')
  await page.getByRole('link', { name: 'Следваща стъпка' }).click()
  await page.getByLabel('Математика ' + tag, { exact: true }).fill('85')
  await page.getByLabel('Оценка ' + tag, { exact: true }).fill('6')
  await page.getByRole('button', { name: 'Запазване на резултатите' }).click()
  await expect(page.getByRole('button', { name: 'Запазване на резултатите' })).toBeDisabled()
  await page.getByRole('link', { name: 'Следваща стъпка' }).click()
  await page.getByLabel('Изберете документ').setInputFiles({
    name: 'education.png', mimeType: 'image/png',
    buffer: Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGNQKYsAAAG0APPBAtnpAAAAAElFTkSuQmCC', 'base64'),
  })
  const uploaded = page.waitForResponse(item => item.request().method() === 'POST' && item.url().endsWith(`/api/applications/${application.id}/documents`))
  await page.getByRole('button', { name: 'Качване на документа' }).click()
  const uploadResponse = await uploaded
  expect(uploadResponse.status()).toBe(200)
  const { documents } = await uploadResponse.json() as { documents: { id: string }[] }
  await expect(page.getByRole('button', { name: 'Преглед', exact: true })).toBeVisible()
  await page.getByRole('button', { name: 'Преглед', exact: true }).click()
  await expect.poll(() => page.getByRole('dialog').locator('img').evaluate((image: HTMLImageElement) => image.naturalWidth)).toBeGreaterThan(0)
  await page.getByRole('button', { name: 'Затваряне на документа' }).click()
  await page.getByRole('link', { name: 'Следваща стъпка' }).click()
  await page.getByRole('button', { name: 'Добавяне на желание', exact: true }).first().click()
  await page.getByRole('button', { name: 'Добавяне на желание', exact: true }).first().click()
  const ordered = page.locator('.preference-list > li')
  await expect(ordered).toHaveCount(2)
  const original = await ordered.first().locator('strong').innerText()
  await page.getByRole('button', { name: /^Надолу:/ }).first().click()
  await expect(ordered.first()).not.toContainText(original.trim())
  await page.getByRole('button', { name: 'Запазване на желанията' }).click()
  await expect(page.getByText('Показва се запазената подредба.')).toBeVisible()
  await inspectWidths(page, 'candidate-preferences')
  await page.getByRole('link', { name: 'Следваща стъпка' }).click()
  await expect(page.getByText('Всички задължителни данни са попълнени.')).toBeVisible()
  return { ...application, documentId: documents[0].id }
}

export async function submitCandidate(page: Page) {
  await expect(page.getByRole('button', { name: 'Изпращане на заявлението', exact: true })).toBeEnabled({ timeout: 25_000 })
  await page.getByRole('button', { name: 'Изпращане на заявлението', exact: true }).click()
  await page.getByRole('button', { name: 'Потвърждавам и изпращам' }).click()
  await expect(page.getByText('Подадено', { exact: true })).toBeVisible()
}

export async function reviewCandidate(page: Page, candidate: Page, account: { email: string; password: string }, campaign: number, registration: number) {
  await login(page, account, 'CommissionMember')
  await expect(page).toHaveURL(/\/commission$/)
  await inspectWidths(page, 'commission-dashboard')
  await page.getByRole('link', { name: 'Заявления', exact: true }).click()
  const search = page.getByRole('searchbox', { name: 'Име или регистрационен номер' })
  await expect(search).toBeVisible()
  await page.getByRole('combobox', { name: 'Кампания', exact: true }).selectOption(String(campaign))
  await expect(page).toHaveURL(new RegExp(`/commission/applications\\?campaignId=${campaign}$`))
  await search.fill(String(registration))
  await page.getByRole('button', { name: 'Търсене' }).click()
  await expect(page.getByRole('link', { name: 'Отвори заявление № ' + registration })).toBeVisible()
  await inspectWidths(page, 'commission-queue')
  await page.getByRole('link', { name: 'Отвори заявление № ' + registration }).click()
  await expect(page.getByText('Примерен Кандидат', { exact: true })).toBeVisible()
  await inspectWidths(page, 'commission-review')
  await page.getByRole('button', { name: 'Документи', exact: true }).click()
  const preview = page.locator('img[src^="blob:"]')
  await expect(preview).toBeVisible()
  await expect.poll(() => preview.evaluate((image: HTMLImageElement) => image.naturalWidth)).toBeGreaterThan(0)
  await inspectWidths(page, 'commission-document')
  await page.getByRole('button', { name: 'Започни преглед' }).click()
  await returnInWorkspace(page)
  await candidate.reload()
  await expect(candidate.getByText('Поправете името на предишното училище.')).toBeVisible()
  await candidate.getByRole('link', { name: /1\s*Лични данни/ }).click()
  await candidate.getByLabel('Предишно училище').fill('Коригирано синтетично училище')
  await candidate.getByRole('button', { name: 'Запазване на данните' }).click()
  await expect(candidate.getByRole('button', { name: 'Запазване на данните' })).toBeDisabled()
  await candidate.getByRole('link', { name: /5\s*Преглед/ }).click()
  await candidate.getByRole('button', { name: 'Изпращане на корекцията' }).click()
  await candidate.getByRole('button', { name: 'Потвърждавам и изпращам' }).click()
  await expect(candidate.getByText('Подадено', { exact: true })).toBeVisible()
  await page.reload()
  await approveInWorkspace(page)
  await page.getByRole('button', { name: 'История', exact: true }).click()
  await expect(page.getByText('Подадена корекция', { exact: true })).toBeVisible()
  await expect(page.getByText('Поправете името на предишното училище.')).toBeVisible()
}
