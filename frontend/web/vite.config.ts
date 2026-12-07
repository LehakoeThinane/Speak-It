import { fileURLToPath, URL } from 'node:url'

import VueI18nPlugin from '@intlify/unplugin-vue-i18n/vite'
import tailwindcss from '@tailwindcss/vite'
import vue from '@vitejs/plugin-vue'
import { defineConfig } from 'vitest/config'

// The browser always talks to one origin (ADR 0005): in development the Vite server proxies /api to the API,
// in production the API serves this build from its wwwroot.
export default defineConfig({
  plugins: [
    vue(),
    tailwindcss(),
    // Messages are compiled at build time and only the runtime is shipped, so the app needs no 'unsafe-eval'
    // under the API's Content-Security-Policy.
    VueI18nPlugin({
      include: [fileURLToPath(new URL('./src/locales/**', import.meta.url))],
      runtimeOnly: true,
      strictMessage: true,
      escapeHtml: true,
    }),
  ],
  resolve: {
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': { target: process.env.API_URL ?? 'http://localhost:5080' },
    },
  },
  build: {
    sourcemap: true,
  },
  test: {
    environment: 'jsdom',
    include: ['tests/unit/**/*.spec.ts'],
    restoreMocks: true,
  },
})
