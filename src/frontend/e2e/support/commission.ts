import { expect, type Page } from '@playwright/test'

export async function openReviewer(page: Page, account: { email: string; password: string }, campaign: number, stage: number, application: number) {
  await page.goto('/login')
  await page.getByLabel('Имейл', { exact: true }).fill(account.email)
  await page.getByLabel('Парола', { exact: true }).fill(account.password)
  await page.getByRole('button', { name: 'Вход', exact: true }).click()
  await expect(page).toHaveURL(/\/commission$/)
  await page.getByLabel('Кампания', { exact: true }).selectOption(String(campaign))
  await page.getByLabel('Етап', { exact: true }).selectOption(String(stage))
  await expect(page.getByText('Очакват преглед', { exact: true })).toBeVisible()
  await expect(page.locator('.commission-statistics .statistic').first()).toContainText('1')
  await page.getByRole('link', { name: 'Към чакащите заявления' }).click()
  await expect(page).toHaveURL(/stageId=/)
  await page.getByRole('searchbox').fill('Няма такова име')
  await page.getByRole('button', { name: 'Търсене' }).click()
  await expect(page.getByText('Няма заявления за избраните филтри')).toBeVisible()
  await page.getByRole('searchbox').fill('Синтетичен')
  await page.getByRole('button', { name: 'Търсене' }).click()
  await page.getByRole('link', { name: /^Отвори заявление №/ }).click()
  await expect(page).toHaveURL(new RegExp('/commission/applications/' + application + '$'))
  await page.getByRole('button', { name: 'Документи', exact: true }).click()
  await expect(page.getByTitle('education.pdf')).toHaveAttribute('src', /^blob:/)
  await page.getByRole('button', { name: 'Резултати и желания' }).click()
  await expect(page.getByText('Бал: 90,87').first()).toBeVisible()
  for (const width of [375, 768, 1024, 1440]) {
    await page.setViewportSize({ width, height: 900 })
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBe(width)
  }
  await page.screenshot({ path: '../../.local/phase12/screenshots/review-1440.png', fullPage: true })
  await page.setViewportSize({ width: 375, height: 900 })
  await page.screenshot({ path: '../../.local/phase12/screenshots/review-375.png', fullPage: true })
  await page.setViewportSize({ width: 1440, height: 900 })
}

export async function returnInWorkspace(page: Page) {
  await page.getByRole('button', { name: 'Върни за корекция' }).click()
  await page.getByRole('button', { name: 'Изпрати за корекция' }).click()
  await expect(page.getByText('Въведете поне 10 знака, включително поне три букви или цифри.')).toBeVisible()
  await page.getByLabel('Коментар за корекция (задължителен)').fill('Поправете името на предишното училище.')
  await page.getByRole('button', { name: 'Изпрати за корекция' }).click()
  await expect(page.locator('.commission-action-panel').getByText('За корекция')).toBeVisible()
}

export async function approveInWorkspace(page: Page) {
  await page.reload()
  await page.getByRole('button', { name: 'Започни преглед' }).click()
  await page.getByRole('button', { name: 'Одобри', exact: true }).click()
  const dialog = page.getByRole('dialog')
  await expect(dialog.getByRole('heading', { name: 'Потвърди одобрението' })).toBeVisible()
  await dialog.getByRole('button', { name: 'Отказ' }).click()
  await expect(page.locator('.commission-action-panel').getByText('В преглед', { exact: true })).toBeVisible()
  await page.getByRole('button', { name: 'Одобри', exact: true }).click()
  await dialog.getByRole('button', { name: 'Потвърди одобрението' }).click()
  await expect(page.locator('.commission-action-panel').getByText('Одобрено', { exact: true })).toBeVisible()
}
