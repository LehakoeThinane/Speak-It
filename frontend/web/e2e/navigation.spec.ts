import { expect, test, type Page } from '@playwright/test'

/**
 * The app shell (UI-G): header, account menu and phone tab bar, checked with the keyboard and through the
 * accessibility tree a screen reader reads. Uses the seeded child learner, so it needs no email or trial.
 */
async function signInAsChild(page: Page): Promise<void> {
  await page.goto('/sign-in')
  await page.getByRole('tab', { name: "I'm a child" }).click()
  await page.getByLabel('Username').fill('lerato')
  await page.getByLabel('PIN').fill('482915')
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page).toHaveURL(/\/dashboard$/)
}

/** No sideways scrolling (WCAG 1.4.10) and every visible control at least 44 px tall (our tap-target rule). */
async function expectPhoneFriendly(page: Page): Promise<void> {
  const overflow = await page.evaluate(
    () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
  )
  expect(overflow, 'horizontal overflow in px').toBeLessThanOrEqual(0)
  const small = await page.evaluate(() =>
    [
      ...document.querySelectorAll<HTMLElement>(
        'main button, main a, header button, header a, nav button, nav a',
      ),
    ]
      .filter((el) => el.offsetParent !== null && el.closest('p') === null)
      // A "stretched" link covers its whole card through ::after, so the card is the real target.
      .filter((el) => !el.classList.contains('after:inset-0'))
      .map((el) => ({
        text: (el.innerText || el.getAttribute('aria-label') || '').trim(),
        height: Math.round(el.getBoundingClientRect().height),
      }))
      .filter((t) => t.height < 44),
  )
  expect(small, 'targets under 44 px').toEqual([])
}

test.describe('wide screens', () => {
  test.use({ viewport: { width: 1280, height: 800 } })

  test('the skip link and section links work from the keyboard', async ({ page }) => {
    await signInAsChild(page)

    // On a fresh page load the first Tab lands on the skip link; following it moves focus to the main content.
    await page.goto('/dashboard')
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible()
    await page.keyboard.press('Tab')
    const skip = page.getByRole('link', { name: 'Skip to main content' })
    await expect(skip).toBeFocused()
    await page.keyboard.press('Enter')
    await expect(page.locator('main')).toBeFocused()

    // The header navigation is one named landmark; the current section is marked for screen readers.
    const nav = page.getByRole('navigation', { name: 'Main navigation' })
    await expect(nav.getByRole('link', { name: 'Home' })).toHaveAttribute('aria-current', 'page')
    await nav.getByRole('link', { name: 'Courses' }).click()
    await expect(page).toHaveURL(/\/courses$/)
    await expect(nav.getByRole('link', { name: 'Courses' })).toHaveAttribute('aria-current', 'page')
    await expect(nav.getByRole('link', { name: 'Home' })).not.toHaveAttribute('aria-current', 'page')

    // The phone tab bar is not shown (or announced) on wide screens.
    await expect(page.getByRole('navigation', { name: 'Sections' })).toBeHidden()

    // What a screen reader hears for the header navigation.
    await expect(nav).toMatchAriaSnapshot(`
      - navigation "Main navigation":
        - link "EnglishSchool"
        - list:
          - listitem:
            - link "Home"
          - listitem:
            - link "Courses"
          - listitem:
            - link "My learning"
        - button "Lerato Open account menu"
    `)
  })

  test('the account menu opens, changes settings and closes from the keyboard', async ({ page }) => {
    await signInAsChild(page)
    const menuButton = page.getByRole('button', { name: /Open account menu/ })

    await menuButton.focus()
    await page.keyboard.press('Enter')
    await expect(menuButton).toHaveAttribute('aria-expanded', 'true')

    // Theme: a labelled radio group, operated with the keyboard. Choosing Dark switches the page at once.
    const dark = page.getByRole('radio', { name: 'Dark' })
    await dark.focus()
    await page.keyboard.press('Space')
    await expect(dark).toBeChecked()
    await expect(page.locator('html')).toHaveClass(/dark/)
    await page.keyboard.press('ArrowLeft')
    await expect(page.getByRole('radio', { name: 'Light' })).toBeChecked()
    await expect(page.locator('html')).not.toHaveClass(/dark/)

    // Larger text: a switch, announced with its on/off state, toggled with Space.
    const larger = page.getByRole('switch', { name: 'Larger text' })
    await larger.focus()
    await page.keyboard.press('Space')
    await expect(larger).toBeChecked()
    await expect(page.locator('html')).toHaveClass(/text-large/)
    await page.keyboard.press('Space')
    await expect(page.locator('html')).not.toHaveClass(/text-large/)

    // Focus is still inside the menu, so Escape closes it.
    await larger.focus()

    // Escape closes the menu and puts focus back on the button that opened it.
    await page.keyboard.press('Escape')
    await expect(menuButton).toHaveAttribute('aria-expanded', 'false')
    await expect(menuButton).toBeFocused()
    await expect(page.getByRole('button', { name: 'Sign out' })).toBeHidden()

    // A click elsewhere closes it too.
    await menuButton.click()
    await expect(page.getByRole('button', { name: 'Sign out' })).toBeVisible()
    await page.locator('main').click({ position: { x: 5, y: 5 } })
    await expect(page.getByRole('button', { name: 'Sign out' })).toBeHidden()
  })
})

test.describe('phones', () => {
  test.use({ viewport: { width: 360, height: 760 } })

  test('the tab bar replaces the header links and the account drawer traps focus', async ({ page }) => {
    await signInAsChild(page)

    const tabs = page.getByRole('navigation', { name: 'Sections' })
    await expect(tabs).toBeVisible()
    await expect(
      page.getByRole('navigation', { name: 'Main navigation' }).getByRole('link', { name: 'Courses' }),
    ).toBeHidden()
    await expect(tabs.getByRole('link', { name: 'Home' })).toHaveAttribute('aria-current', 'page')

    await tabs.getByRole('link', { name: 'Courses' }).click()
    await expect(page).toHaveURL(/\/courses$/)
    await expect(tabs.getByRole('link', { name: 'Courses' })).toHaveAttribute('aria-current', 'page')

    // Account opens a modal drawer: focus moves inside, Escape closes it and focus returns to the tab.
    const account = tabs.getByRole('button', { name: 'Account' })
    await account.click()
    const drawer = page.getByRole('dialog', { name: 'Account' })
    await expect(drawer).toBeVisible()
    await expect(account).toHaveAttribute('aria-expanded', 'true')
    expect(await drawer.evaluate((el) => el.contains(document.activeElement))).toBe(true)
    await expect(drawer.getByRole('button', { name: 'Sign out' })).toBeVisible()
    await page.keyboard.press('Escape')
    await expect(drawer).toBeHidden()
    await expect(account).toBeFocused()

    await expect(tabs).toMatchAriaSnapshot(`
      - navigation "Sections":
        - list:
          - listitem:
            - link "Home"
          - listitem:
            - link "Courses"
          - listitem:
            - link "My learning"
          - listitem:
            - button "Account" [expanded=false]
    `)
  })

  for (const theme of ['light', 'dark'] as const) {
    test(`learner pages fit a 360 px phone, ${theme}`, async ({ page }, testInfo) => {
      await page.addInitScript((t) => localStorage.setItem('es.preferences.theme', t), theme)
      await signInAsChild(page)
      for (const [name, path, heading] of [
        ['dashboard', '/dashboard', 'Welcome, Lerato'],
        ['catalogue', '/courses', 'Find a course'],
        ['my-learning', '/learn', 'My learning'],
      ] as const) {
        await page.goto(path)
        await expect(page.getByRole('heading', { level: 1, name: heading })).toBeVisible()
        await page.waitForLoadState('networkidle')
        await expectPhoneFriendly(page)
        await testInfo.attach(`${name}-360-${theme}.png`, {
          body: await page.screenshot({ fullPage: true }),
          contentType: 'image/png',
        })
      }
    })
  }
})
