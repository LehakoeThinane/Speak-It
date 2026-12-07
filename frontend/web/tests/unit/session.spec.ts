import { QueryClient, QueryObserver } from '@tanstack/vue-query'
import { describe, expect, it, vi } from 'vitest'

import { invalidateSession, sessionQueryKey } from '@/api/session'

const get = vi.fn()

vi.mock('@/api', () => ({ api: { client: { GET: (...args: unknown[]) => get(...args) } } }))

describe('invalidateSession', () => {
  it('updates components already watching the session (the header) after sign-in', async () => {
    const queryClient = new QueryClient()
    get.mockResolvedValueOnce({ data: undefined, response: new Response(null, { status: 401 }) })

    // The header subscribes while signed out.
    const { fetchSession } = await import('@/api/session')
    const header = new QueryObserver(queryClient, { queryKey: sessionQueryKey, queryFn: fetchSession })
    const seen: unknown[] = []
    const unsubscribe = header.subscribe((result) => seen.push(result.data))
    await vi.waitFor(() => expect(seen).toContain(null))

    // Sign-in succeeds; the session is refreshed.
    const me = { user: { id: 'u1' }, account: null, learners: [], roles: [] }
    get.mockResolvedValueOnce({ data: me, response: new Response(null, { status: 200 }) })
    await invalidateSession(queryClient)

    await vi.waitFor(() => expect(header.getCurrentResult().data).toEqual(me))
    unsubscribe()
  })
})
