import { describe, expect, it, vi } from 'vitest'

import { createApiClient } from '@/api/client'

/** A fake API: records every request and answers by path. */
function fakeApi(answers: Record<string, () => Response> = {}) {
  const requests: Request[] = []
  let tokenCount = 0
  const fetch = vi.fn((input: Request) => {
    requests.push(input)
    const path = new URL(input.url, 'http://local').pathname
    if (path === '/api/v1/antiforgery') {
      tokenCount += 1
      return Promise.resolve(Response.json({ headerName: 'X-XSRF-TOKEN', token: `token-${tokenCount}` }))
    }
    const answer = answers[`${input.method} ${path}`]
    return Promise.resolve(answer ? answer() : new Response(null, { status: 204 }))
  })
  const api = (onUnauthorized = vi.fn()) => ({
    ...createApiClient({
      baseUrl: 'http://local',
      fetch: fetch as unknown as typeof globalThis.fetch,
      onUnauthorized,
    }),
    onUnauthorized,
  })
  const calls = (path: string) => requests.filter((r) => new URL(r.url).pathname === path)
  return { api, requests, calls }
}

const signInBody = { email: 'a@example.com', password: 'correct horse battery', rememberMe: false }

describe('API client wrapper', () => {
  it('sends the antiforgery header on writes, fetching the token once', async () => {
    const fake = fakeApi()
    const { client } = fake.api()

    await client.POST('/api/v1/auth/forgot-password', { body: { email: 'a@example.com' } })
    await client.POST('/api/v1/auth/resend-confirmation', { body: { email: 'a@example.com' } })

    expect(fake.calls('/api/v1/antiforgery')).toHaveLength(1)
    const writes = fake.requests.filter((r) => r.method === 'POST')
    expect(writes.map((r) => r.headers.get('X-XSRF-TOKEN'))).toEqual(['token-1', 'token-1'])
  })

  it('does not fetch a token for reads', async () => {
    const fake = fakeApi({ 'GET /api/v1/me': () => new Response(null, { status: 401 }) })
    const { client } = fake.api()

    await client.GET('/api/v1/me')

    expect(fake.calls('/api/v1/antiforgery')).toHaveLength(0)
    expect(fake.requests[0]?.headers.has('X-XSRF-TOKEN')).toBe(false)
  })

  it('fetches a new token after signing in, because tokens are bound to the user', async () => {
    const fake = fakeApi()
    const { client } = fake.api()

    await client.POST('/api/v1/auth/sign-in', { body: signInBody })
    await client.POST('/api/v1/auth/sign-out')

    const writes = fake.requests.filter((r) => r.method === 'POST')
    expect(writes.map((r) => r.headers.get('X-XSRF-TOKEN'))).toEqual(['token-1', 'token-2'])
  })

  it('fetches a new token after the two-factor step, which completes staff sign-in', async () => {
    const fake = fakeApi()
    const { client } = fake.api()

    await client.POST('/api/v1/auth/sign-in/two-factor', {
      body: { code: '123456', recoveryCode: null, rememberMe: false },
    })
    await client.POST('/api/v1/auth/sign-out')

    const writes = fake.requests.filter((r) => r.method === 'POST')
    expect(writes.map((r) => r.headers.get('X-XSRF-TOKEN'))).toEqual(['token-1', 'token-2'])
  })

  it('keeps the token when sign-in fails', async () => {
    const fake = fakeApi({ 'POST /api/v1/auth/sign-in': () => new Response(null, { status: 401 }) })
    const { client } = fake.api()

    await client.POST('/api/v1/auth/sign-in', { body: signInBody })
    await client.POST('/api/v1/auth/forgot-password', { body: { email: 'a@example.com' } })

    expect(fake.calls('/api/v1/antiforgery')).toHaveLength(1)
  })

  it('reports a lost session when an authenticated call gets 401', async () => {
    const fake = fakeApi({ 'GET /api/v1/learners/abc': () => new Response(null, { status: 401 }) })
    const { client, onUnauthorized } = fake.api()

    await client.GET('/api/v1/learners/{id}', { params: { path: { id: 'abc' } } })

    expect(onUnauthorized).toHaveBeenCalledOnce()
  })

  it('treats 401 from sign-in and from /me as normal answers, not a lost session', async () => {
    const fake = fakeApi({
      'POST /api/v1/auth/sign-in': () => new Response(null, { status: 401 }),
      'GET /api/v1/me': () => new Response(null, { status: 401 }),
    })
    const { client, onUnauthorized } = fake.api()

    await client.POST('/api/v1/auth/sign-in', { body: signInBody })
    await client.GET('/api/v1/me')

    expect(onUnauthorized).not.toHaveBeenCalled()
  })

  it('replaces the token after a write is rejected with 400', async () => {
    const fake = fakeApi({
      'POST /api/v1/auth/forgot-password': () =>
        Response.json({ code: 'antiforgery.invalid' }, { status: 400 }),
    })
    const { client } = fake.api()

    await client.POST('/api/v1/auth/forgot-password', { body: { email: 'a@example.com' } })
    await client.POST('/api/v1/auth/forgot-password', { body: { email: 'a@example.com' } })

    expect(fake.calls('/api/v1/antiforgery')).toHaveLength(2)
  })
})
