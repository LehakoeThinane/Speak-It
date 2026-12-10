import { expect, test } from '@playwright/test'

import { linkTo, waitForEmail } from './mailpit'

/**
 * The Stage 1a journey, through the real UI, API, database, outbox and email:
 * register as an adult → confirm from the email → sign in → see the dashboard → sign out.
 */
test('an adult registers, confirms their email, signs in, sees the dashboard and signs out', async ({
  page,
  request,
}) => {
  const email = `e2e-${Date.now()}-${Math.floor(Math.random() * 1e6)}@example.com`
  const password = 'correct horse battery staple'
  const birthYear = new Date().getFullYear() - 30

  // Register.
  await page.goto('/register')
  await expect(page.getByRole('heading', { level: 1, name: 'Create an account' })).toBeVisible()
  await page.getByLabel("I'm learning for myself").check()
  await page.getByLabel('Email address').fill(email)
  await page.getByLabel('Password', { exact: true }).fill(password)
  await page.getByLabel('Your name').fill('Playwright Learner')
  await page.getByLabel('Year of birth').fill(String(birthYear))
  await page.getByLabel('Country').selectOption('ZA')
  await page.getByLabel(/I have read and accept the privacy policy/).check()
  await page.getByRole('button', { name: 'Create account' }).click()

  await expect(page.getByRole('heading', { name: 'Check your email' })).toBeVisible()

  // Signing in before confirming is refused with a clear message.
  await page.goto('/sign-in')
  await page.getByLabel('Email address').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByRole('alert')).toContainText('Please confirm your email address first')

  // Confirm from the link in the email (sent by the outbox, delivered to Mailpit).
  const text = await waitForEmail(request, email, '/confirm-email')
  await page.goto(linkTo(text, '/confirm-email'))
  await expect(page.getByRole('status')).toContainText('Your email address is confirmed')

  // Sign in.
  await page.getByRole('link', { name: 'Sign in' }).first().click()
  await page.getByLabel('Email address').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()

  // Dashboard.
  await expect(page).toHaveURL(/\/dashboard$/)
  await expect(page.getByRole('heading', { level: 1, name: 'Welcome, Playwright Learner' })).toBeVisible()
  // A new learner has no courses yet, so Home shows how to get started.
  await expect(page.getByRole('heading', { name: 'Get started in 3 steps' })).toBeVisible()
  await expect(page.getByRole('main').getByRole('link', { name: 'Browse courses' }).first()).toBeVisible()

  // Sign out: back to sign-in, and the dashboard is protected again.
  await page.getByRole('button', { name: /account menu/i }).click()
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page).toHaveURL(/\/sign-in/)
  await page.goto('/dashboard')
  await expect(page).toHaveURL(/\/sign-in\?redirect=(%2F|\/)dashboard/)
})

test('a seeded child signs in with username and PIN on the child tab', async ({ page }) => {
  await page.goto('/sign-in')
  await page.getByRole('tab', { name: "I'm a child" }).click()
  await page.getByLabel('Username').fill('lerato')
  await page.getByLabel('PIN').fill('482915')
  await page.getByRole('button', { name: 'Sign in' }).click()

  await expect(page).toHaveURL(/\/dashboard$/)
  await expect(page.getByRole('heading', { level: 1, name: 'Welcome, Lerato', exact: true })).toBeVisible()
})
