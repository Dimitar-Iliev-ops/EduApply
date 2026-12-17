import { expect, test } from '@playwright/test'

for (const width of [375, 390, 768, 1024, 1280, 1440, 1920]) {
  test(`public foundation at ${width}px`, async ({ page }) => {
    const errors: string[] = []
    page.on('pageerror', error => errors.push(error.message))
    page.on('console', message => { if (message.type() === 'error') errors.push(message.text()) })
    await page.setViewportSize({ width, height: 900 })
    await page.route('**/api/**', route => {
      if (route.request().url().includes('/auth/')) return route.fulfill({ json: { requestToken: 'test-csrf' } })
      return route.fulfill({ json: { items: [], totalCount: 0, page: 1, pageSize: 9 } })
    })
    await page.goto('/')
    await expect(page.getByRole('heading', { name: /Училищен прием/ })).toBeVisible()
    await page.evaluate(() => document.fonts.ready)
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBe(width)
    await page.screenshot({ path: `../../.local/phase10/screenshots/home-${width}.png`, fullPage: true })
    await page.getByRole('link', { name: 'Вижте кампаниите' }).click()
    await expect(page.getByText('Няма открити кампании')).toBeVisible()
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBe(width)
    expect(errors).toEqual([])
  })
}

test('invalid route and anonymous access have intentional states', async ({ page }) => {
  await page.goto('/not-a-page')
  await expect(page.getByRole('heading', { name: 'Страницата не е намерена' })).toBeVisible()
  await page.goto('/candidate')
  await expect(page).toHaveURL(/\/login$/)
  await expect(page.getByRole('heading', { name: 'Вход в EduApply' })).toBeVisible()
})

test('dialog traps focus and returns it on Escape', async ({ page }) => {
  await page.goto('/dev/components')
  const trigger = page.getByRole('button', { name: 'Преглед на потвърждение' })
  await trigger.click()
  await expect(page.getByRole('alertdialog')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Отказ', exact: true })).toBeFocused()
  await page.keyboard.press('Escape')
  await expect(page.getByRole('alertdialog')).toHaveCount(0)
  await expect(trigger).toBeFocused()
})

test('confirmation content stays within short viewports', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 170 })
  await page.goto('/dev/components')
  await page.getByRole('button', { name: 'Преглед на потвърждение' }).click()
  const dialog = page.getByRole('alertdialog')
  await expect(dialog).toBeVisible()
  await expect.poll(() => dialog.evaluate(element => {
    const box = element.getBoundingClientRect()
    return box.top >= 0 && box.bottom <= innerHeight && element.scrollHeight > element.clientHeight
  })).toBe(true)
  await expect(dialog.getByRole('button', { name: 'Отказ', exact: true })).toBeFocused()
})
