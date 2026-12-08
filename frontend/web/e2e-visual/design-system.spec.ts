import { expect, test } from '@playwright/test'

const widths = [360, 768, 1024, 1440]
const themes = ['light', 'dark'] as const

for (const width of widths) {
  for (const theme of themes) {
    test(`design system at ${width}px, ${theme}`, async ({ page }, testInfo) => {
      const errors: string[] = []
      page.on('console', (message) => {
        // Chrome logs every 4xx response (the expected signed-out 401) as an error; only script errors count.
        if (message.type() === 'error' && !message.text().startsWith('Failed to load resource')) {
          errors.push(message.text())
        }
      })
      page.on('pageerror', (error) => errors.push(error.message))
      // There is no API behind vite preview: answer as a signed-out visitor would get.
      await page.route('**/api/**', (route) =>
        route.fulfill({ status: 401, contentType: 'application/problem+json', body: '{"status":401}' }),
      )

      await page.setViewportSize({ width, height: 900 })
      await page.goto('/design-system')
      await expect(page.getByRole('heading', { level: 1, name: 'Design system' })).toBeVisible()

      if (theme === 'dark') {
        await page.getByRole('button', { name: 'Dark mode' }).click()
        await expect(page.locator('html')).toHaveClass(/dark/)
      }

      // Nothing may push the page sideways at any breakpoint (WCAG 1.4.10 reflow). Wide tables scroll inside
      // their own frame, so they don't count.
      const overflow = await page.evaluate(
        () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
      )
      expect(overflow, 'horizontal overflow in px').toBeLessThanOrEqual(0)

      // Every visible button and link is a 44 px target (our rule; WCAG 2.5.8 asks for 24 px). Inline links in
      // running text are exempt under WCAG, so only standalone ones are checked.
      const small = await page.evaluate(() =>
        [...document.querySelectorAll<HTMLElement>('main button, main a, header button, header a')]
          .filter((el) => el.offsetParent !== null && el.closest('p') === null)
          .map((el) => ({
            text: (el.innerText || el.getAttribute('aria-label') || '').trim(),
            height: el.getBoundingClientRect().height,
          }))
          .filter((t) => t.height < 44),
      )
      expect(small, 'targets under 44 px').toEqual([])

      expect(errors, 'console errors').toEqual([])

      await testInfo.attach(`design-system-${width}-${theme}.png`, {
        body: await page.screenshot({ fullPage: true }),
        contentType: 'image/png',
      })
    })
  }
}
