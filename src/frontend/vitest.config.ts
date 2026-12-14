import { defineConfig, mergeConfig } from 'vitest/config'
import vite from './vite.config.ts'

export default mergeConfig(vite, defineConfig({
  test: { environment: 'jsdom', environmentOptions: { jsdom: { url: 'https://eduapply.test/' } }, include: ['src/**/*.test.{ts,tsx}'], setupFiles: ['./src/test/setup.ts'] },
}))
