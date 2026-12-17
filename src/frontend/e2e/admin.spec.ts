import { expect, test, type Page } from '@playwright/test'
import { randomUUID } from 'node:crypto'
import { readFileSync, writeFileSync } from 'node:fs'
import { NativeApi } from './support/native.ts'
import { acceptanceWidths, compose, inspectWidths, integration, login, prepareCandidate, reviewCandidate, submitCandidate, watchFailures } from './support/integration.ts'

type Entity = { id: number; rowVersion: string }
type Application = { application: Entity & { registrationNumber: number }; reviews: Entity[] }

async function save(page: Page, resource: string, button = 'Запази', expected = 201, method = 'POST') {
  const response = page.waitForResponse(item => item.request().method() === method &&
    new RegExp('/api/admin/' + resource + (method === 'PUT' ? '/[0-9]+$' : '$')).test(new URL(item.url()).pathname))
  await page.getByRole('button', { name: button, exact: true }).click()
  const result = await response
  expect(result.status()).toBe(expected)
  return await result.json() as Entity
}
async function waitFor(time: number) {
  while (Date.now() < time + 300) await new Promise(resolve => setTimeout(resolve, Math.min(8000, Math.max(100, time + 300 - Date.now()))))
}

test(integration ? 'all three roles complete admission, correction and publication through the browser' : 'administrator configures admission, validates and executes ranking, and publishes from the browser', async ({ page, browser, baseURL }) => {
  test.setTimeout(integration ? 650_000 : 520_000)
  page.setDefaultTimeout(integration ? 25_000 : 13_000)
  const tag = randomUUID().slice(0, 8).toUpperCase()
  const network: string[] = []
  page.on('pageerror', error => network.push(error.message))
  page.on('response', response => { if (response.status() >= 500) network.push(new URL(response.url()).pathname + ' ' + response.status()) })
  const fixture = compose ? 'phase14-compose-admin.json' : 'phase06-smoke-admin.json'
  const administrator = JSON.parse(readFileSync('../../.local/security/' + fixture, 'utf8')) as { email: string; password: string }
  await new Promise(resolve => setTimeout(resolve, 60_000))
  if (integration) {
    await page.goto('/')
    await inspectWidths(page, 'public-home')
    await page.goto('/login')
    await inspectWidths(page, 'login')
    await page.goto('/forgot-password')
    await inspectWidths(page, 'forgot-password')
    await page.goto('/reset-password')
    await inspectWidths(page, 'reset-password')
    await page.goto('/login')
  } else await page.goto('/login')
  await page.getByLabel('Имейл', { exact: true }).fill(administrator.email)
  await page.getByLabel('Парола', { exact: true }).fill(administrator.password)
  await page.getByRole('button', { name: 'Вход', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Административно табло' })).toBeVisible()
  await expect(page.getByText('Кандидатски профили', { exact: true })).toBeVisible()
  if (integration) await inspectWidths(page, 'admin-dashboard')
  async function createFromList(label: string, button = 'Създай') {
    await page.getByRole('navigation', { name: 'Администраторски портал' }).getByRole('link', { name: label, exact: true }).click()
    await page.getByRole('link', { name: button, exact: true }).click()
  }
  await createFromList('Кампании')
  await page.getByLabel('Име *', { exact: true }).fill('Кампания ' + tag)
  await page.getByLabel('Начална учебна година').fill('2027')
  const campaign = await save(page, 'campaigns')
  await expect(page).toHaveURL(new RegExp('/campaigns/' + campaign.id + '$'))

  await createFromList('Училища')
  await page.getByLabel('Име *', { exact: true }).fill('Училище ' + tag)
  await page.getByLabel('Код *', { exact: true }).fill(tag)
  await page.getByLabel('Град').fill('София')
  const school = await save(page, 'schools')
  await createFromList('Специалности')
  await page.getByLabel('Име *', { exact: true }).fill('Програма ' + tag)
  await page.getByLabel('Код *', { exact: true }).fill(tag)
  await page.getByLabel('Училище *', { exact: true }).selectOption(String(school.id))
  await page.getByLabel('Специалност', { exact: true }).fill('Математика')
  const program = await save(page, 'programs')
  async function subject(name: string, code: string, grade: boolean) {
    await createFromList('Учебни предмети')
    await page.getByLabel('Име *', { exact: true }).fill(name)
    await page.getByLabel('Код *', { exact: true }).fill(tag + code)
    await page.getByLabel('Тип резултат').selectOption(grade ? 'Grade' : 'ExamScore')
    await page.getByLabel('Минимум').fill(grade ? '2' : '0')
    await page.getByLabel('Максимум').fill(grade ? '6' : '100')
    return save(page, 'subjects')
  }
  const math = await subject('Математика ' + tag, 'M', false)
  const bg = await subject('Български ' + tag, 'B', false)
  const grade = await subject('Оценка ' + tag, 'G', true)

  await createFromList('Формули за бал')
  await page.getByLabel('Име *', { exact: true }).fill('Формула ' + tag)
  await page.getByLabel('Стратегия').selectOption('ExamAndGrade:1')
  await page.getByLabel('Максимален бал').fill('106')
  await page.getByLabel('Предмет 1').selectOption(String(math.id))
  await page.getByRole('button', { name: 'Добави компонент' }).click()
  await page.getByLabel('Предмет 2').selectOption(String(grade.id))
  await page.getByLabel('Коефициент 2').fill('6')
  await page.getByLabel('Математика ' + tag, { exact: true }).fill('85')
  await page.getByLabel('Оценка ' + tag, { exact: true }).fill('6')
  await page.getByRole('button', { name: 'Изчисли пример' }).click()
  await expect(page.getByRole('region', { name: 'Разбивка на бала' })).toContainText('91')
  await page.setViewportSize({ width: 1440, height: 900 })
  await page.screenshot({ path: '../../.local/phase13/screenshots/formula-desktop.png', fullPage: true })
  if (integration) await inspectWidths(page, 'admin-formula')
  const formula = await save(page, 'formulas', 'Запази формула')
  await page.getByRole('link', { name: 'Нова версия' }).click()
  await page.getByLabel('Описание').fill('Проверена версия')
  const version = await save(page, 'formulas', 'Запази формула', 200, 'PUT')
  expect(version.id).not.toBe(formula.id)
  await expect(page.getByRole('link', { name: 'Версия 1 · Формула ' + tag })).toBeVisible()

  await createFromList('Паралелки')
  await page.getByLabel('Кампания *', { exact: true }).selectOption(String(campaign.id))
  await page.getByLabel('Училище *', { exact: true }).selectOption(String(school.id))
  await page.getByLabel('Програма *', { exact: true }).selectOption(String(program.id))
  await page.getByLabel('Име *', { exact: true }).fill('Паралелка ' + tag)
  await page.getByLabel('Код *', { exact: true }).fill(tag)
  await page.getByLabel('Капацитет').fill('0')
  await page.getByLabel('Формула за бал').selectOption(String(version.id))
  await page.getByRole('button', { name: 'Запази', exact: true }).click()
  await expect(page.getByText('Стойността е извън допустимия диапазон.')).toBeVisible()
  await page.getByLabel('Капацитет').fill('2')
  const classroom = await save(page, 'classes')
  if (integration) {
    await createFromList('Паралелки')
    await inspectWidths(page, 'admin-management')
    await page.getByLabel('Кампания *', { exact: true }).selectOption(String(campaign.id))
    await page.getByLabel('Училище *', { exact: true }).selectOption(String(school.id))
    await page.getByLabel('Програма *', { exact: true }).selectOption(String(program.id))
    await page.getByLabel('Име *', { exact: true }).fill('Втора паралелка ' + tag)
    await page.getByLabel('Код *', { exact: true }).fill(tag + '2')
    await page.getByLabel('Капацитет').fill('1')
    await page.getByLabel('Формула за бал').selectOption(String(formula.id))
    await save(page, 'classes')
  }


  await createFromList('Комисии', 'Нов член на комисия')
  const reviewer = { email: 'phase13-review-' + tag + '@example.test', password: 'Synthetic!aA1-' + randomUUID() }
  await page.getByLabel('Име *', { exact: true }).fill('Синтетичен')
  await page.getByLabel('Фамилия *', { exact: true }).fill('Рецензент')
  await page.getByLabel('Имейл *', { exact: true }).fill(reviewer.email)
  await page.getByLabel('Начална парола').fill(reviewer.password)
  await save(page, 'users/commission', 'Създай акаунт')
  await expect(page.getByText('Член на комисия', { exact: true }).first()).toBeVisible()

  const opening = Math.floor(Date.now() / 60000) * 60000 + 120000
  const review = opening + 60000
  const ranking = review + (integration ? 120000 : 60000)
  const sofia = new Intl.DateTimeFormat('sv-SE', { timeZone: 'Europe/Sofia', year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', hourCycle: 'h23' })
  await createFromList('Етапи')
  await page.getByLabel('Кампания *', { exact: true }).selectOption(String(campaign.id))
  await page.getByLabel('Име *', { exact: true }).fill('Първи етап ' + tag)
  await page.getByLabel('Пореден номер').fill('1')
  for (const [label, time] of [
    ['Начало на кандидатстването', opening], ['Край на кандидатстването', review], ['Начало на прегледа', review],
    ['Краен срок за корекции', ranking], ['Край на прегледа', ranking], ['Класиране от', ranking], ['Публикуване от', ranking],
  ] as const) await page.getByLabel(label).fill(sofia.format(time).replace(' ', 'T'))
  const stage = await save(page, 'stages')
  await expect(page.getByRole('heading', { name: 'Първи етап ' + tag })).toBeVisible()
  await page.getByRole('link', { name: 'Кампания ' + tag, exact: true }).click()
  await page.getByRole('button', { name: 'Активирай', exact: true }).click()
  await page.getByRole('alertdialog').getByRole('button', { name: 'Активирай', exact: true }).click()
  await expect(page.getByText('Активна', { exact: true })).toBeVisible()
  const candidateAccount = { email: 'acceptance-candidate-' + tag + '@example.test', password: 'Synthetic!aA1-' + randomUUID() }
  let registrationNumber: number
  let browserEvidence: { applicationId: number; documentId: string } | undefined
  if (integration) {
    const candidateContext = await browser.newContext({ baseURL, viewport: { width: 1440, height: 900 } })
    const candidate = await candidateContext.newPage()
    watchFailures(candidate, network)
    const application = await prepareCandidate(candidate, candidateAccount, campaign.id, tag)
    registrationNumber = application.registrationNumber
    browserEvidence = { applicationId: application.id, documentId: application.documentId }
    await waitFor(opening)
    await submitCandidate(candidate)
    await inspectWidths(candidate, 'candidate-submitted')
    console.log('Candidate submitted through the browser. Waiting for the review window.')
    await waitFor(review)
    const reviewerContext = await browser.newContext({ baseURL, viewport: { width: 1440, height: 900 } })
    const member = await reviewerContext.newPage()
    watchFailures(member, network)
    await reviewCandidate(member, candidate, reviewer, campaign.id, registrationNumber)
    await reviewerContext.close()
    await candidateContext.close()
    console.log('Correction was resubmitted and approved through the browser. Waiting for the ranking window.')
  } else {
    // The Candidate and Commission APIs create approved evidence for the administrator browser workflow.
    const candidate = new NativeApi()
    await candidate.token()
    await candidate.send('POST', '/api/auth/register', { ...candidateAccount, confirmPassword: candidateAccount.password, firstName: 'Примерен', lastName: 'Кандидат' }, 201)
    await candidate.signIn(candidateAccount)
    await candidate.send('GET', '/api/admin/reports/dashboard', undefined, 403)
    const profile = await candidate.send<Entity>('GET', '/api/candidates/me')
    await candidate.send('PUT', '/api/candidates/me', { rowVersion: profile.rowVersion, dateOfBirth: '2012-01-15', city: 'София', addressLine: 'Примерен адрес' })
    let app = await candidate.send<Application>('POST', '/api/applications', { campaignId: campaign.id, stageId: stage.id }, 201)
    registrationNumber = app.application.registrationNumber
    const appId = app.application.id
    const path = '/api/applications/' + appId
    async function edit(suffix: string, body: Record<string, unknown>) {
      app = await candidate.send<Application>('PUT', path + suffix, { ...body, rowVersion: app.application.rowVersion })
    }
    await edit('', { previousSchoolName: 'Примерно училище' })
    await edit('/exam-results', { results: [{ subjectId: math.id, score: 85 }, { subjectId: grade.id, score: 6 }] })
    await edit('/preferences', { classIds: [classroom.id] })
    const boundary = 'EduApply' + tag
    const multipart = [
      '--' + boundary + '\r\nContent-Disposition: form-data; name="rowVersion"\r\n\r\n' + app.application.rowVersion,
      '--' + boundary + '\r\nContent-Disposition: form-data; name="category"\r\n\r\nEducationCertificate',
      '--' + boundary + '\r\nContent-Disposition: form-data; name="file"; filename="fixture.pdf"\r\nContent-Type: application/pdf\r\n\r\n%PDF-1.7\nSynthetic fixture\n%%EOF',
      '--' + boundary + '--\r\n',
    ].join('\r\n')
    app = await candidate.send<Application>('POST', path + '/documents', multipart, 200, 'multipart/form-data; boundary=' + boundary)
    const member = new NativeApi()
    await member.signIn(reviewer)
    console.log('Administrator created the graph and formula versions. Waiting for the real admission gates.')
    await waitFor(opening)
    app = await candidate.send<Application>('POST', path + '/submit', { rowVersion: app.application.rowVersion, requestId: randomUUID() })
    await waitFor(review)
    const reviewPath = '/api/commission/applications/' + appId
    const started = await member.send<Application>('POST', reviewPath + '/start-review', { rowVersion: app.application.rowVersion })
    await member.send('POST', reviewPath + '/approve', { rowVersion: started.application.rowVersion, reviewRowVersion: started.reviews.at(-1)?.rowVersion })
  }
  await page.goto('/admin/applications?search=' + registrationNumber)
  await expect(page.getByRole('link', { name: String(registrationNumber), exact: true })).toBeVisible()
  await page.goto('/admin/rankings')
  await page.getByRole('combobox', { name: 'Кампания', exact: true }).selectOption(String(campaign.id))
  await page.getByRole('combobox', { name: 'Етап', exact: true }).selectOption(String(stage.id))
  await page.getByRole('combobox', { name: 'Математика', exact: true }).selectOption(String(math.id))
  await page.getByRole('combobox', { name: 'Български език', exact: true }).selectOption(String(bg.id))
  await page.getByRole('combobox', { name: 'Паралелка ' + tag, exact: true }).selectOption(String(grade.id))
  if (integration) {
    await page.getByRole('combobox', { name: 'Втора паралелка ' + tag, exact: true }).selectOption(String(grade.id))
    await inspectWidths(page, 'ranking-setup')
  }
  await waitFor(ranking)
  await page.getByRole('button', { name: 'Провери готовността' }).click()
  await expect(page.getByText('Входните данни са готови.')).toBeVisible()
  await page.getByRole('button', { name: 'Изпълни класиране' }).click()
  await page.getByRole('alertdialog').getByRole('button', { name: 'Изпълни', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Заетост по паралелки' })).toBeVisible()
  const runUrl = page.url()
  await expect(page.locator('progress[value="1"]')).toHaveCount(1)
  await page.getByRole('combobox', { name: 'Училище', exact: true }).selectOption(String(school.id))
  const resultTable = page.getByRole('table', { name: 'Резултати от класирането' })
  await expect(resultTable).toContainText(String(registrationNumber))
  await expect(resultTable).toContainText('Примерен Кандидат')
  await page.getByRole('button', { name: 'Разбивка' }).click()
  await expect(page.getByRole('heading', { name: /Разбивка/ })).toBeVisible()
  await page.getByRole('button', { name: 'Публикувай резултатите', exact: true }).click()
  await page.getByRole('alertdialog').getByRole('button', { name: 'Публикувай', exact: true }).click()
  await expect(page.getByText('Публикувани резултати', { exact: true })).toBeVisible()
  await page.goto('/admin/rankings/history?status=Published')
  await expect(page.getByRole('table', { name: 'Класирания' })).toContainText('Публикувано')
  if (integration) await inspectWidths(page, 'ranking-history')
  await page.goto(runUrl)
  await expect(page.getByText('Публикувани резултати', { exact: true })).toBeVisible()
  await expect(page.locator('.commission-events').getByText('Публикувано', { exact: true })).toBeVisible()
  for (const width of acceptanceWidths) {
    await page.setViewportSize({ width, height: 900 })
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBe(width)
  }
  if (integration) {
    await inspectWidths(page, 'ranking-published')
    const resultContext = await browser.newContext({ baseURL, viewport: { width: 1440, height: 900 } })
    const resultPage = await resultContext.newPage()
    watchFailures(resultPage, network)
    await login(resultPage, candidateAccount, 'Candidate')
    await resultPage.getByRole('link', { name: 'Резултати', exact: true }).click()
    await expect(resultPage.getByText('Класирани сте!')).toBeVisible()
    await expect(resultPage.getByText(/Желание № 1 · Бал 91/)).toBeVisible()
    await inspectWidths(resultPage, 'candidate-results')
    await resultContext.close()
  } else {
    await page.screenshot({ path: '../../.local/phase13/screenshots/ranking-desktop.png', fullPage: true })
    await page.setViewportSize({ width: 375, height: 900 })
    await page.screenshot({ path: '../../.local/phase13/screenshots/ranking-mobile.png', fullPage: true })
  }
  expect(network).toEqual([])
  if (compose && browserEvidence) {
    const runId = new URL(runUrl).pathname.split('/').at(-1)
    writeFileSync('../../.local/security/phase14-demo-compose-browser-v16.json', JSON.stringify({
      ...browserEvidence, campaignId: campaign.id, runId, candidates: [candidateAccount],
    }), { encoding: 'utf8', mode: 0o600 })
  }
})
