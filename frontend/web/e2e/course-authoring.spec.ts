import { createHmac } from 'node:crypto'

import { expect, test, type Page } from '@playwright/test'

/** Seeded by the API in Development (DevelopmentSeeder). */
const ADMIN_EMAIL = 'admin@englishschool.local'
const PASSWORD = 'Dev-password-2026'
const STAFF_AUTHENTICATOR_KEY = 'DEVSTAFFTWOFACTORKEYDEVSTAFFTWOF'

/** The current RFC 6238 code (SHA-1, 6 digits, 30 seconds) for a base32 key, as an authenticator app shows it. */
function totp(base32: string, now = Date.now()): string {
  const alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567'
  let bits = ''
  for (const char of base32.replace(/=+$/, '')) bits += alphabet.indexOf(char).toString(2).padStart(5, '0')
  const key = Buffer.from(bits.match(/.{8}/g)!.map((byte) => parseInt(byte, 2)))
  const counter = Buffer.alloc(8)
  counter.writeBigUInt64BE(BigInt(Math.floor(now / 30_000)))
  const hmac = createHmac('sha1', key).update(counter).digest()
  const offset = hmac[hmac.length - 1]! & 0xf
  return String((hmac.readUInt32BE(offset) & 0x7fffffff) % 1_000_000).padStart(6, '0')
}

async function signInAsAdmin(page: Page): Promise<void> {
  await page.goto('/sign-in')
  await page.getByLabel('Email address').fill(ADMIN_EMAIL)
  await page.getByLabel('Password').fill(PASSWORD)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.getByLabel('6-digit code').fill(totp(STAFF_AUTHENTICATOR_KEY))
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page).toHaveURL(/\/dashboard$/)
}

/**
 * The Stage 2 journey, through the real UI, API, database, background jobs and the local fake video host:
 * create a course → add a week → upload a video and wait for it to be ready → write a reading → preview as a
 * learner → send for review → publish.
 */
test('an admin builds a course with a video and a reading, previews it and publishes it', async ({
  page,
}) => {
  const title = `E2E course ${Date.now()}`

  await signInAsAdmin(page)

  // Create the course; it opens straight in the builder.
  await page.getByRole('link', { name: 'Courses' }).first().click()
  await page.getByRole('button', { name: 'New course' }).click()
  const createDialog = page.getByRole('dialog')
  await createDialog.getByLabel('Track').selectOption({ label: 'Adults' })
  await createDialog.getByLabel('Level (CEFR)').selectOption('B1')
  await createDialog.getByLabel('Course title').fill(title)
  await createDialog.getByRole('button', { name: 'Create course' }).click()
  await expect(page.getByRole('heading', { level: 1, name: `${title}, version 1` })).toBeVisible()
  await expect(page.getByText('Add at least one module.')).toBeVisible()

  // Add week 1.
  await page.getByRole('textbox', { name: 'Module title' }).fill('Meeting people')
  await page.getByRole('button', { name: 'Add module' }).click()
  await expect(page.getByRole('heading', { name: 'Week 1: Meeting people' })).toBeVisible()

  // A video item: upload a file and wait until the host has "encoded" it.
  await page.getByRole('button', { name: 'Add item' }).click()
  const drawer = page.getByRole('dialog')
  await drawer.getByRole('textbox', { name: 'Title', exact: true }).fill('Saying hello')
  await drawer.getByLabel('Choose a video file').setInputFiles({
    name: 'hello.mp4',
    mimeType: 'video/mp4',
    buffer: Buffer.alloc(256 * 1024, 7),
  })
  await expect(drawer.getByRole('status')).toContainText('Ready', { timeout: 60_000 })
  await drawer.getByRole('button', { name: 'Add item' }).click()
  await expect(page.getByText('Saying hello')).toBeVisible()

  // A reading, checked in the preview tab first.
  await page.getByRole('combobox', { name: 'New item type' }).selectOption('Reading')
  await page.getByRole('button', { name: 'Add item' }).click()
  await drawer.getByRole('textbox', { name: 'Title', exact: true }).fill('Greetings around the world')
  await drawer
    .getByRole('textbox', { name: 'Reading text' })
    .fill('## Hello\n\nPeople greet each other in **many** ways.')
  await drawer.getByRole('tab', { name: 'Preview' }).click()
  await expect(drawer.getByRole('heading', { name: 'Hello' })).toBeVisible()
  await drawer.getByRole('button', { name: 'Add item' }).click()
  await expect(page.getByText('Greetings around the world')).toBeVisible()

  // Nothing left on the checklist.
  await expect(page.getByText('Everything is ready. You can send it for review.')).toBeVisible()

  // The learner preview shows both lessons as a learner will see them.
  await page.getByRole('link', { name: 'Preview as a learner' }).click()
  await expect(page.getByText('This is how learners will see this version.')).toBeVisible()
  await page.getByText('Greetings around the world').click()
  await expect(page.getByRole('heading', { name: 'Hello' })).toBeVisible()
  await page.getByText('Saying hello').click()
  await expect(page.getByText('Learners will watch the video here.')).toBeVisible()
  await page.goBack()

  // Review and publish (in development one admin may publish their own work).
  await page.getByRole('button', { name: 'Send for review' }).click()
  await expect(page.getByText('In review', { exact: true })).toBeVisible()
  await page.getByRole('button', { name: 'Publish' }).click()
  await expect(page.getByText('Published', { exact: true })).toBeVisible()
  await expect(page.getByText(/This version is not a draft/)).toBeVisible()

  // The course list shows the live version.
  await page.getByRole('link', { name: 'Courses' }).first().click()
  await expect(page.getByRole('row', { name: new RegExp(title) })).toContainText('Version 1')
})
