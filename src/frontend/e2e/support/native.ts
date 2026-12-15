import { request } from 'node:https'
import { readFileSync } from 'node:fs'
import { randomUUID } from 'node:crypto'

const origin = 'https://localhost:7210'
const ca = readFileSync('../../.local/security/gateway/tls.crt')
export class NativeApi {
  private cookies = new Map<string, string>()
  private csrf = ''
  private access = ''
  private expires = 0
  async send<T = Record<string, unknown>>(method: string, path: string, body?: unknown, expected = 200, contentType = 'application/json'): Promise<T> {
    if (this.access && Date.now() >= this.expires - 15_000 && !path.includes('/auth/')) await this.refresh()
    const headers: Record<string, string> = { Cookie: [...this.cookies.values()].join('; ') }
    if (this.csrf) headers['X-CSRF-TOKEN'] = this.csrf
    if (this.access) headers.Authorization = 'Bearer ' + this.access
    if (body !== undefined) headers['Content-Type'] = contentType
    return new Promise((resolve, reject) => {
      const req = request(origin + path, { method, headers, ca, timeout: 35_000 }, response => {
        for (const cookie of response.headers['set-cookie'] ?? []) {
          const pair = cookie.split(';')[0]
          this.cookies.set(pair.split('=')[0], pair)
        }
        const chunks: Buffer[] = []
        response.on('data', chunk => chunks.push(chunk))
        response.on('end', () => {
          if (response.statusCode !== expected) return reject(new Error(method + ' ' + path + ': expected ' + expected + ', received ' + response.statusCode))
          const bytes = Buffer.concat(chunks).toString('utf8')
          resolve((bytes && response.headers['content-type']?.includes('json') ? JSON.parse(bytes) : bytes) as T)
        })
        response.on('error', reject)
      })
      req.on('timeout', () => req.destroy(new Error('Native request timed out')))
      req.on('error', reject)
      req.end(body === undefined ? undefined : contentType.startsWith('multipart/form-data') ? String(body) : JSON.stringify(body))
    })
  }
  async token() { this.csrf = (await this.send<{ requestToken: string }>('GET', '/api/auth/csrf')).requestToken }
  private accept(value: { accessToken: string; expiresUtc: string }) { this.access = value.accessToken; this.expires = Date.parse(value.expiresUtc) }
  async signIn(account: { email: string; password: string }) {
    await this.token()
    this.accept(await this.send<{ accessToken: string; expiresUtc: string }>('POST', '/api/auth/login', { email: account.email, password: account.password }))
  }
  async refresh() { await this.token(); this.accept(await this.send<{ accessToken: string; expiresUtc: string }>('POST', '/api/auth/refresh')) }
}
type Entity = { id: number; rowVersion: string }
export async function nativeScenario(reviewOpen = 150) {
  const admin = new NativeApi()
  await admin.signIn(JSON.parse(readFileSync('../../.local/security/phase06-smoke-admin.json', 'utf8')))
  const tag = randomUUID().slice(0, 8).toUpperCase()
  const create = (resource: string, body: unknown) => admin.send<Entity>('POST', '/api/admin/' + resource, body, 201)
  const campaign = await create('campaigns', { name: 'Портал — проверка ' + tag, academicYearStart: 2027, admissionInformation: 'Синтетична проверка на кандидатския портал.' })
  const school = await create('schools', { code: tag, name: 'Проверка — училище ' + tag, city: 'София' })
  const program = await create('programs', { schoolId: school.id, code: tag, name: 'Математика и технологии ' + tag })
  const math = await create('subjects', { code: tag + 'M', name: 'Математика ' + tag, minimumScore: 0, maximumScore: 100, resultType: 'ExamScore' })
  const bg = await create('subjects', { code: tag + 'B', name: 'Български език ' + tag, minimumScore: 0, maximumScore: 100, resultType: 'ExamScore' })
  const grade = await create('subjects', { code: tag + 'G', name: 'Оценка от диплома ' + tag, minimumScore: 2, maximumScore: 6, resultType: 'Grade' })
  const formula = await create('formulas', { name: 'Бал ' + tag, strategyKey: 'WeightedExams', maximumScore: 106, components: [{ subjectId: math.id, coefficient: 1 }, { subjectId: grade.id, coefficient: 1 }] })
  const classes = []
  for (const n of [1, 2]) classes.push(await create('classes', { campaignId: campaign.id, schoolId: school.id, programId: program.id, code: tag + n, name: 'Паралелка ' + n + ' ' + tag, capacity: 1, scoreFormulaId: formula.id }))
  const now = Date.now()
  const stageInput: Record<string, unknown> = { campaignId: campaign.id, name: 'Първи етап', sequence: 1 }
  // Real UTC gates; no application clock override. Enough time for an interactive browser journey.
  for (const [field, seconds] of Object.entries({ applicationsOpenUtc: 10, applicationsCloseUtc: reviewOpen, reviewOpenUtc: reviewOpen, correctionDeadlineUtc: 270, reviewCloseUtc: 300, rankingAvailableUtc: 300, publicationNotBeforeUtc: 315 })) stageInput[field] = new Date(now + seconds * 1000).toISOString()
  const stage = await create('stages', stageInput)
  await admin.send('POST', '/api/admin/campaigns/' + campaign.id + '/activate', { rowVersion: campaign.rowVersion })
  const account = { firstName: 'Synthetic', lastName: 'Reviewer', email: 'phase11-review-' + tag + '@example.test', password: 'Synthetic!aA1-' + randomUUID() }
  await admin.send('POST', '/api/admin/users/commission', account, 201)
  const member = new NativeApi()
  await member.signIn(account)
  return { admin, member, campaign, stage, stageInput, classes, math, bg, grade, tag, reviewerAccount: { email: account.email, password: account.password } }
}
