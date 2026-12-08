import { defineConfig, devices } from '@playwright/test'

/**
 * Visual check of the design system (UI-1). Builds the app with the /design-system route switched on, serves it with
 * `vite preview`, and visits it at each breakpoint in both themes. No API is needed. Screenshots are attached to the
 * HTML report (pnpm exec playwright show-report playwright-report-visual) rather than compared with baselines, which
 * differ between operating systems.
 */
export default defineConfig({
  testDir: './e2e-visual',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'playwright-report-visual' }]],
  outputDir: 'test-results-visual',
  use: { baseURL: 'http://localhost:4174', trace: 'retain-on-failure' },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: {
    command:
      'pnpm exec vite build --outDir dist-visual && pnpm exec vite preview --outDir dist-visual --port 4174 --strictPort',
    url: 'http://localhost:4174/design-system',
    env: { VITE_DESIGN_SYSTEM: 'true' },
    reuseExistingServer: !process.env.CI,
    timeout: 120_000,
  },
})
