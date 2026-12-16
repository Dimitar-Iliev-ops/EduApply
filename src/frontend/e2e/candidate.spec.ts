import { expect, test } from '@playwright/test'
import { randomUUID } from 'node:crypto'
import { nativeScenario, NativeApi } from './support/native.ts'

import { approveInWorkspace, openReviewer, returnInWorkspace } from './support/commission.ts'

const commission = process.env.EDUAPPLY_FRONTEND_E2E_COMMISSION === '1'

type Review = { application: { rowVersion: string }; reviews: { rowVersion: string }[] }
for (const flow of commission ? ['approve', 'return'] : ['publication']) {
test(flow === 'approve' ? 'commission approves a browser-submitted application' : flow === 'return' ? 'commission returns, candidate corrects, and commission approves the new submission' : 'real candidate browser journey, private files, return, resubmission and published assignment', async ({ page, browser }) => {
  test.setTimeout(450_000)
  page.setDefaultTimeout(12_000)
  console.log('Allowing the existing Identity rate-limit window to clear before live verification.')
  await new Promise(resolve => setTimeout(resolve, 60_000))
  const scenario = await nativeScenario(commission ? 75 : 150)
  const exceptions: string[] = []
  const network: string[] = []
  page.on('pageerror', error => exceptions.push(error.message))
  page.on('console', message => {
    if (message.type() !== 'error') return
    // An anonymous bootstrap intentionally receives 401 from refresh; all workflow failures remain errors.
    if (/status of 401/.test(message.text()) && message.location().url.endsWith('/api/auth/refresh')) return
    exceptions.push(message.text())
  })
  page.on('response', response => {
    if (response.status() >= 500) network.push(response.request().method() + ' ' + new URL(response.url()).pathname + ' ' + response.status())
  })
  const email = 'phase11-' + randomUUID() + '@example.test'
  const password = 'Synthetic!aA1-' + randomUUID()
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
  console.log('Registered and signed in through the browser.')
  await page.getByRole('link', { name: 'Моят профил', exact: true }).last().click()
  await page.getByLabel('Дата на раждане').fill('2011-05-10')
  await page.getByLabel('Населено място').fill('София')
  await page.getByLabel('Адрес', { exact: true }).fill('Синтетичен адрес')
  await page.getByRole('button', { name: 'Запазване на профила' }).click()
  await expect(page.getByText('Всички промени са запазени')).toBeVisible()
  await page.getByRole('link', { name: 'Заявления', exact: true }).click()
  await page.getByLabel('Кампания', { exact: true }).selectOption(String(scenario.campaign.id))
  await page.getByRole('button', { name: 'Създаване на заявление' }).click()
  await expect(page).toHaveURL(/\/applications\/\d+\/edit$/)
  const id = Number(page.url().match(/applications\/(\d+)/)![1])
  await page.getByLabel('Предишно училище').fill('Синтетично училище')
  await page.getByRole('button', { name: 'Запазване на данните' }).click()
  await expect(page.getByRole('button', { name: 'Запазване на данните' })).toBeDisabled()
  await page.getByRole('link', { name: 'Следваща стъпка' }).click()
  await page.getByLabel('Математика ' + scenario.tag, { exact: true }).fill('101')
  await page.getByRole('button', { name: 'Запазване на резултатите' }).click()
  await expect(page.getByText(/Въведете число от 0 до 100/)).toBeVisible()
  await page.getByLabel('Математика ' + scenario.tag, { exact: true }).fill('85,25')
  await page.getByLabel('Оценка от диплома ' + scenario.tag, { exact: true }).fill('5,62')
  await page.getByRole('button', { name: 'Запазване на резултатите' }).click()
  await expect(page.getByRole('button', { name: 'Запазване на резултатите' })).toBeDisabled()
  await page.getByRole('link', { name: 'Следваща стъпка' }).click()
  await page.getByLabel('Изберете документ').setInputFiles({ name: 'education.pdf', mimeType: 'application/pdf', buffer: Buffer.from('%PDF-1.7\nSynthetic private fixture\n%%EOF\n') })
  const uploaded = page.waitForResponse(response => response.request().method() === 'POST' && response.url().endsWith('/documents'))
  await page.getByRole('button', { name: 'Качване на документа' }).click()
  const uploadedResponse = await uploaded
  expect(uploadedResponse.status()).toBe(200)
  const uploadedDocument = (await uploadedResponse.json()).documents[0]
  await expect(page.getByRole('button', { name: 'Преглед', exact: true })).toBeVisible()
  await page.getByRole('button', { name: 'Преглед', exact: true }).click()
  await expect(page.getByRole('dialog')).toBeVisible()
  await expect(page.getByTitle('education.pdf')).toHaveAttribute('src', /^blob:/)
  await page.getByRole('button', { name: 'Затваряне на документа' }).click()
  await page.getByRole('link', { name: 'Следваща стъпка' }).click()
  await page.getByRole('button', { name: 'Добавяне на желание', exact: true }).first().click()
  await page.getByRole('button', { name: 'Добавяне на желание', exact: true }).first().click()
  const items = page.locator('.preference-list > li')
  await expect(items).toHaveCount(2)
  await page.getByRole('button', { name: /^Надолу:/ }).first().click()
  await expect(items.first()).toContainText('Паралелка 2')
  // Pointer drag restores the first class to first preference.
  const source = await page.getByRole('button', { name: 'Преместване на желание 1' }).boundingBox()
  const destination = await page.getByRole('button', { name: 'Преместване на желание 2' }).boundingBox()
  if (!source || !destination) throw new Error('Missing drag handles')
  await page.mouse.move(source.x + 12, source.y + 12); await page.mouse.down()
  await page.mouse.move(destination.x + 12, destination.y + 25, { steps: 12 }); await page.mouse.up()
  await expect(items.first()).toContainText('Паралелка 1')
  await expect(page.locator('.preference-item.dragging')).toHaveCount(0)
  await page.getByRole('button', { name: 'Преместване на желание 1' }).focus()
  await page.keyboard.press('Space')
  await expect(page.locator('.preference-item.dragging')).toHaveCount(1)
  await page.keyboard.press('ArrowDown')
  await expect(page.getByText('Нова позиция 2', { exact: true })).toHaveCount(1)
  await page.keyboard.press('Space')
  await expect(items.first()).toContainText('Паралелка 2')
  await page.getByRole('button', { name: /^Премахване: Паралелка 1/ }).click()
  await expect(items).toHaveCount(1)
  await page.getByRole('button', { name: 'Добавяне на желание', exact: true }).click()
  await page.getByRole('button', { name: 'Запазване на желанията' }).click()
  await expect(page.getByText('Показва се запазената подредба.')).toBeVisible()
  await expect(page.locator('.score-detail').first()).toContainText('90,87')
  for (const width of [375, 768, 1024, 1440]) {
    await page.setViewportSize({ width, height: 900 })
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBe(width)
  }
  await page.evaluate(() => { (document.activeElement as HTMLElement)?.blur(); window.scrollTo(0, 0) })
  await page.screenshot({ path: (commission ? '../../.local/phase12/screenshots' : '../../.local/phase11/screenshots') + '/preferences-1440.png', fullPage: true, mask: [page.locator('.account-trigger')], maskColor: '#e8f2eb' })
  await page.setViewportSize({ width: 375, height: 850 })
  await page.screenshot({ path: (commission ? '../../.local/phase12/screenshots' : '../../.local/phase11/screenshots') + '/preferences-375.png', fullPage: true, mask: [page.locator('.account-trigger')], maskColor: '#e8f2eb' })
  await page.setViewportSize({ width: 1440, height: 950 })
  await page.reload()
  await expect(items.first()).toContainText('Паралелка 2')
  await page.getByRole('link', { name: 'Следваща стъпка' }).click()
  await expect(page.getByText('Всички задължителни данни са попълнени.')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Изпращане на заявлението', exact: true })).toBeEnabled({ timeout: 25_000 })
  await page.getByRole('button', { name: 'Изпращане на заявлението', exact: true }).click()
  await expect(page.getByRole('alertdialog')).toBeVisible()
  await page.getByRole('button', { name: 'Потвърждавам и изпращам' }).click()
  await expect(page.getByText('Подадено', { exact: true })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Следваща стъпка' })).toHaveCount(0)
  const ownerDocument = await page.evaluate(async id => {
    // The browser's private document API is exercised above; this only remembers its id for a second user's ownership denial.
    const element = document.querySelector('h1')
    return { id, heading: element?.textContent }
  }, id)
  expect(ownerDocument.heading).toContain('Заявление №')
  const verifyLate = commission ? undefined : await (async () => {
  const other = new NativeApi()
  await other.token()
  const otherAccount = { firstName: 'Synthetic', lastName: 'Other', email: 'phase11-other-' + randomUUID() + '@example.test', password: 'Synthetic!aA1-' + randomUUID() }
  await other.send('POST', '/api/auth/register', { ...otherAccount, confirmPassword: otherAccount.password }, 201)
  await other.signIn(otherAccount)
  await other.send('GET', '/api/applications/' + id, undefined, 404)
  const lateDraft = await other.send<{ application: { id: number; rowVersion: string } }>('POST', '/api/applications', { campaignId: scenario.campaign.id, stageId: scenario.stage.id }, 201)
  await other.send('GET', '/api/applications/' + id + '/documents/' + uploadedDocument.id + '?preview=true', undefined, 404)
  await scenario.admin.send('GET', '/api/commission/applications/' + id, undefined, 403)
    return () => other.send('POST', '/api/applications/' + lateDraft.application.id + '/submit', { rowVersion: lateDraft.application.rowVersion, requestId: randomUUID() }, 409)
  })()
  const waitUntil = async (value: unknown) => {
    while (Date.now() < Date.parse(String(value)) + 200) await new Promise(resolve => setTimeout(resolve, Math.min(10_000, Date.parse(String(value)) + 250 - Date.now())))
  }
  console.log('Candidate submission verified; waiting for the real review window.')
  await waitUntil(scenario.stageInput.reviewOpenUtc)
  await verifyLate?.()
  const reviewPath = '/api/commission/applications/' + id
  const reviewContext = commission ? await browser.newContext({ baseURL: 'https://localhost:5174' }) : undefined
  const reviewPage = await reviewContext?.newPage()
  if (reviewPage) {
    await page.goto('/commission')
    await expect(page.getByRole('heading', { name: 'Достъпът е ограничен' })).toBeVisible()
    await page.goto('/candidate/applications/' + id + '/edit?step=4')
    await openReviewer(reviewPage, scenario.reviewerAccount, scenario.campaign.id, scenario.stage.id, id)
    if (flow === 'approve') {
      await approveInWorkspace(reviewPage)
      await reviewContext?.close()
      await page.reload()
      await expect(page.getByText('Одобрено', { exact: true })).toBeVisible()
      expect(network).toEqual([])
      return
    }
    const queueDetail = await scenario.member.send<Review>('GET', reviewPath)
    await scenario.member.send('POST', reviewPath + '/start-review', { rowVersion: queueDetail.application.rowVersion })
    await reviewPage.getByRole('button', { name: 'Започни преглед' }).click()
    await expect(reviewPage.getByRole('alert')).toContainText('Проверете обновения статус')
    await returnInWorkspace(reviewPage)
  } else {
  const queueDetail = await scenario.member.send<Review>('GET', reviewPath)
  const started = await scenario.member.send<Review>('POST', reviewPath + '/start-review', { rowVersion: queueDetail.application.rowVersion })
  await scenario.member.send('POST', reviewPath + '/return', { rowVersion: started.application.rowVersion, reviewRowVersion: started.reviews.at(-1)!.rowVersion, comment: 'Поправете името на предишното училище.' })
  }
  await page.reload()
  await expect(page.getByText('Поправете името на предишното училище.')).toBeVisible()
  await page.getByRole('link', { name: /1\s*Лични данни/ }).click()
  await page.getByLabel('Предишно училище').fill('Коригирано синтетично училище')
  await page.getByRole('button', { name: 'Запазване на данните' }).click()
  await expect(page.getByRole('button', { name: 'Запазване на данните' })).toBeDisabled()
  await page.getByRole('link', { name: /5\s*Преглед/ }).click()
  await page.getByRole('button', { name: 'Изпращане на корекцията' }).click()
  await page.getByRole('button', { name: 'Потвърждавам и изпращам' }).click()
  await expect(page.getByText('Подадено', { exact: true })).toBeVisible()
  if (reviewPage) {
    await reviewPage.reload()
    await approveInWorkspace(reviewPage)
    await reviewPage.getByRole('button', { name: 'История', exact: true }).click()
    await expect(reviewPage.getByText('Подадена корекция', { exact: true })).toBeVisible()
    await expect(reviewPage.getByText('Поправете името на предишното училище.')).toBeVisible()
    await reviewPage.getByRole('link', { name: 'Табло', exact: true }).first().click()
    await reviewPage.getByLabel('Кампания', { exact: true }).selectOption(String(scenario.campaign.id))
    await expect(reviewPage.locator('.commission-statistics .statistic').filter({ hasText: 'Одобрени заявления' })).toContainText('1')
    await reviewContext?.close()
    await page.reload()
    await expect(page.getByText('Одобрено', { exact: true })).toBeVisible()
    expect(network).toEqual([])
    return
  }
  const corrected = await scenario.member.send<Review>('GET', reviewPath)
  const again = await scenario.member.send<Review>('POST', reviewPath + '/start-review', { rowVersion: corrected.application.rowVersion })
  await scenario.member.send('POST', reviewPath + '/approve', { rowVersion: again.application.rowVersion, reviewRowVersion: again.reviews.at(-1)!.rowVersion, comment: 'Данните са проверени.' })
  await page.getByRole('link', { name: 'Резултати', exact: true }).click()
  await expect(page.getByText('Все още няма публикувани резултати')).toBeVisible()
  console.log('Correction and resubmission verified; waiting for the real ranking window.')
  await waitUntil(scenario.stageInput.rankingAvailableUtc)
  const run = await scenario.admin.send<{ id: string; rowVersion: string }>('POST', '/api/rankings/execute', {
    campaignId: scenario.campaign.id, stageId: scenario.stage.id, requestId: randomUUID(),
    tieBreak: { mathematicsSubjectId: scenario.math.id, bulgarianSubjectId: scenario.bg.id, gradeSubjects: scenario.classes.map(item => ({ classId: item.id, subjectId: scenario.grade.id })) },
  })
  await page.reload()
  await expect(page.getByText('Все още няма публикувани резултати')).toBeVisible()
  await waitUntil(scenario.stageInput.publicationNotBeforeUtc)
  await scenario.admin.send('POST', '/api/rankings/' + run.id + '/publish', { rowVersion: run.rowVersion })
  await page.reload()
  await expect(page.getByText('Класирани сте!')).toBeVisible()
  await expect(page.getByText('Паралелка 2 ' + scenario.tag, { exact: true })).toBeVisible()
  await expect(page.getByText('Проверка — училище ' + scenario.tag, { exact: true })).toBeVisible()
  await expect(page.getByText('Желание № 1 · Бал 90,87')).toBeVisible()
  await page.screenshot({ path: '../../.local/phase11/screenshots/result-1440.png', fullPage: true, mask: [page.locator('.account-trigger')], maskColor: '#e8f2eb' })
  expect(exceptions).toEqual([])
  expect(network).toEqual([])
})
}
