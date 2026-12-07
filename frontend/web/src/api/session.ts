import { useQuery, type QueryClient } from '@tanstack/vue-query'

import { api, type MeResponse } from '.'

export const sessionQueryKey = ['session'] as const

/** GET /api/v1/me: the session, or null when signed out (401). Other failures are real errors. */
export async function fetchSession(): Promise<MeResponse | null> {
  const { data, response } = await api.client.GET('/api/v1/me')
  if (response.status === 401) {
    return null
  }
  if (!data) {
    throw new Error(`Could not load the session (HTTP ${response.status}).`)
  }
  return data
}

/** The current session for components. Server state lives in TanStack Query, not Pinia (CLAUDE.md). */
export function useSession() {
  return useQuery({ queryKey: sessionQueryKey, queryFn: fetchSession, staleTime: 60_000 })
}

/** Loads the session for route guards, using the cached value when it's fresh. */
export function loadSession(queryClient: QueryClient): Promise<MeResponse | null> {
  return queryClient.fetchQuery({ queryKey: sessionQueryKey, queryFn: fetchSession, staleTime: 60_000 })
}

/**
 * After sign-in or sign-out: reload the session, and everything else cached for the previous user.
 * Reset (not remove) keeps the cache entry, so components already watching it, like the header, get the new
 * session. Removing it left them showing the old one (found by the end-to-end test).
 */
export async function invalidateSession(queryClient: QueryClient): Promise<void> {
  await queryClient.resetQueries({ queryKey: sessionQueryKey })
  await queryClient.invalidateQueries({ predicate: (query) => query.queryKey[0] !== sessionQueryKey[0] })
}
