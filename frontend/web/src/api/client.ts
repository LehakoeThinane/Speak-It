import createClient, { type Client, type Middleware } from 'openapi-fetch'

import type { paths } from './schema'

/** Paths whose 401 is an expected answer (wrong password, not signed in yet), not a lost session. */
const EXPECTED_401 = [/\/api\/v1\/auth\//, /\/api\/v1\/me$/]

/** Calls after which the antiforgery token is stale: tokens are bound to the signed-in user. */
const SESSION_CHANGING = [/\/api\/v1\/auth\/sign-in(\/child|\/two-factor)?$/, /\/api\/v1\/auth\/sign-out$/]

const UNSAFE_METHODS = new Set(['POST', 'PUT', 'PATCH', 'DELETE'])

export interface ApiClientOptions {
  /** Defaults to the page's own origin (the API serves the app, or Vite proxies /api in development). */
  baseUrl?: string
  /** Injected in tests. */
  fetch?: typeof globalThis.fetch
  /** Called when an authenticated call gets 401: the session has ended, so go to sign-in. */
  onUnauthorized?: () => void
}

export interface ApiClient {
  /** The generated, fully typed client. The only way the app talks to the API (CLAUDE.md). */
  client: Client<paths>
  /** Forget the antiforgery token so the next write fetches a fresh one. */
  resetAntiforgeryToken: () => void
}

/**
 * Wraps the generated openapi-fetch client with what every call needs:
 * - the antiforgery header on POST/PUT/PATCH/DELETE (ADR 0004), fetched once and re-fetched after sign-in/out;
 * - a hook for 401s on authenticated calls, so the app can send the user to sign-in.
 */
export function createApiClient(options: ApiClientOptions = {}): ApiClient {
  const baseUrl = options.baseUrl ?? ''
  const doFetch = options.fetch ?? globalThis.fetch.bind(globalThis)
  let token: Promise<string> | undefined

  async function fetchToken(): Promise<string> {
    const response = await doFetch(
      new Request(`${baseUrl}/api/v1/antiforgery`, { credentials: 'same-origin' }),
    )
    if (!response.ok) {
      throw new Error(`Could not get an antiforgery token (HTTP ${response.status}).`)
    }
    const body = (await response.json()) as { token: string }
    return body.token
  }

  function resetAntiforgeryToken(): void {
    token = undefined
  }

  const middleware: Middleware = {
    async onRequest({ request }) {
      if (UNSAFE_METHODS.has(request.method)) {
        token ??= fetchToken().catch((error: unknown) => {
          token = undefined
          throw error
        })
        request.headers.set('X-XSRF-TOKEN', await token)
      }
      return request
    },
    onResponse({ request, response }) {
      const path = new URL(request.url, 'http://local').pathname

      if (response.ok && SESSION_CHANGING.some((p) => p.test(path))) {
        resetAntiforgeryToken()
      }

      if (response.status === 400 && UNSAFE_METHODS.has(request.method)) {
        // A rejected token (for example after the session changed elsewhere) is replaced on the next write.
        resetAntiforgeryToken()
      }

      if (response.status === 401 && !EXPECTED_401.some((p) => p.test(path))) {
        options.onUnauthorized?.()
      }

      return response
    },
  }

  const client = createClient<paths>({ baseUrl, fetch: doFetch, credentials: 'same-origin' })
  client.use(middleware)

  return { client, resetAntiforgeryToken }
}
