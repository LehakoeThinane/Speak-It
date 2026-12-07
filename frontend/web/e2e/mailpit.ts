import type { APIRequestContext } from '@playwright/test'

const MAILPIT = process.env.E2E_MAILPIT_URL ?? 'http://localhost:8025'

interface SearchResult {
  messages: { ID: string }[]
}

interface Message {
  Text: string
}

/**
 * Waits for the newest email to `to` whose text contains `contains`, using Mailpit's API, and returns its plain text.
 * The app sends email from a background job, so it can take a moment to arrive.
 */
export async function waitForEmail(
  request: APIRequestContext,
  to: string,
  contains: string,
  timeoutMs = 20_000,
): Promise<string> {
  const deadline = Date.now() + timeoutMs
  while (Date.now() < deadline) {
    const search = await request.get(`${MAILPIT}/api/v1/search`, { params: { query: `to:"${to}"` } })
    const { messages } = (await search.json()) as SearchResult
    for (const { ID } of messages) {
      const message = (await (await request.get(`${MAILPIT}/api/v1/message/${ID}`)).json()) as Message
      if (message.Text.includes(contains)) {
        return message.Text
      }
    }
    await new Promise((resolve) => setTimeout(resolve, 500))
  }
  throw new Error(`No email to ${to} containing "${contains}" within ${timeoutMs} ms.`)
}

/** The first link in the text that goes to `path` (for example "/confirm-email"). */
export function linkTo(text: string, path: string): string {
  const match = text.match(new RegExp(`https?://\\S+${path}\\?\\S+`))
  if (!match) {
    throw new Error(`No ${path} link in the email.`)
  }
  return match[0]
}
