import { defineConfig, devices } from '@playwright/test'
import { X509Certificate, createHash } from 'node:crypto'
import { readFileSync } from 'node:fs'

const integration = process.env.EDUAPPLY_FRONTEND_E2E_INTEGRATION === '1'
const compose = integration && process.env.EDUAPPLY_FRONTEND_E2E_COMPOSE === '1'
const admin = process.env.EDUAPPLY_FRONTEND_E2E_ADMIN === '1'
const commission = process.env.EDUAPPLY_FRONTEND_E2E_COMMISSION === '1'
const candidate = process.env.EDUAPPLY_FRONTEND_E2E_CANDIDATE === '1'
const live = process.env.EDUAPPLY_FRONTEND_E2E_LIVE === '1'
const fixtureTls = compose || process.env.EDUAPPLY_FRONTEND_HTTPS === '1'
const pin = fixtureTls ? createHash('sha256').update(new X509Certificate(readFileSync('../../.local/security/frontend/tls.crt'))
  .publicKey.export({ type: 'spki', format: 'der' })).digest('base64') : undefined
const baseURL = compose ? 'https://localhost:8443' : fixtureTls ? 'https://localhost:5174' : 'http://127.0.0.1:5173'

export default defineConfig({
  testDir: './e2e',
  testMatch: integration || admin ? '**/admin.spec.ts' : commission ? '**/candidate.spec.ts' : candidate ? '**/candidate*.spec.ts' : live ? '**/live.spec.ts' : '**/foundation.spec.ts',
  workers: 1,
  expect: { timeout: integration ? 15_000 : 5_000 },
  reporter: 'list',
  outputDir: compose ? '../../.local/phase16/playwright-results' : integration ? '../../.local/phase14/playwright-results' : admin ? '../../.local/phase13/playwright-results' : commission ? '../../.local/phase12/commission-results' : '../../.local/phase11/' + (candidate ? 'candidate-results' : live ? 'live-results' : 'foundation-results'),
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'], baseURL, trace: integration ? 'retain-on-failure' : 'off',
    launchOptions: { args: pin ? ['--ignore-certificate-errors-spki-list=' + pin] : [] } } }],
  webServer: compose ? undefined : { command: integration || commission ? 'npm run preview -- --host localhost --port 5174 --strictPort' : 'npm run dev',
    port: fixtureTls ? 5174 : 5173, reuseExistingServer: true },
})
