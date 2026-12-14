import { readFileSync } from 'node:fs'
import { Agent } from 'node:https'
import { fileURLToPath } from 'node:url'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { defineConfig, type ProxyOptions } from 'vite'

const authenticated = process.env.EDUAPPLY_FRONTEND_HTTPS === '1'
const security = (name: string) => new URL('../../.local/security/' + name, import.meta.url)
const target: ProxyOptions = authenticated
  ? { target: 'https://localhost:7210', agent: new Agent({ ca: readFileSync(security('gateway/tls.crt')) }), changeOrigin: true }
  : { target: 'http://127.0.0.1:5210' }

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
  server: {
    host: authenticated ? 'localhost' : '127.0.0.1',
    port: authenticated ? 5174 : 5173,
    strictPort: true,
    https: authenticated ? { cert: readFileSync(security('frontend/tls.crt')), key: readFileSync(security('frontend/tls.key')) } : undefined,
    proxy: { '/api': target, '/docs': target, '/swagger': target },
  },
})
