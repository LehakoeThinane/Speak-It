import { describe, expect, it } from 'vitest'
import type { RouteLocationNormalized, RouteMeta } from 'vue-router'

import type { MeResponse } from '@/api'
import { decide, safeRedirect } from '@/router/guards'

function route(meta: RouteMeta, fullPath = '/somewhere'): RouteLocationNormalized {
  return { meta, fullPath } as RouteLocationNormalized
}

function session(accountType: 'Adult' | 'Guardian' | null): MeResponse {
  return {
    user: {
      id: 'u1',
      kind: accountType ? 'Holder' : 'Staff',
      email: 'a@example.com',
      userName: 'a@example.com',
    },
    account: accountType ? { id: 'a1', type: accountType, countryCode: 'ZA', preferredLanguage: 'en' } : null,
    learners: [],
    roles: [],
  }
}

describe('route guards', () => {
  it('lets anyone open public pages', () => {
    expect(decide(route({}), null)).toBe(true)
  })

  it('sends signed-out users to sign-in and remembers where they were going', () => {
    expect(decide(route({ requiresAuth: true }, '/dashboard?tab=1'), null)).toEqual({
      name: 'sign-in',
      query: { redirect: '/dashboard?tab=1' },
    })
  })

  it('lets signed-in users into protected pages', () => {
    expect(decide(route({ requiresAuth: true }), session('Adult'))).toBe(true)
  })

  it('sends signed-in users away from sign-in and register', () => {
    expect(decide(route({ guestOnly: true }), session('Adult'))).toEqual({ name: 'dashboard' })
    expect(decide(route({ guestOnly: true }), null)).toBe(true)
  })

  it('keeps guardian-only pages for guardians', () => {
    const meta = { requiresAuth: true, requiresGuardian: true }
    expect(decide(route(meta), session('Guardian'))).toBe(true)
    expect(decide(route(meta), session('Adult'))).toEqual({ name: 'dashboard' })
    expect(decide(route(meta), session(null))).toEqual({ name: 'dashboard' })
    expect(decide(route(meta), null)).toEqual({ name: 'sign-in', query: { redirect: '/somewhere' } })
  })
})

describe('post-sign-in redirect', () => {
  it('accepts paths inside the app', () => {
    expect(safeRedirect('/children/new')).toBe('/children/new')
  })

  it.each(['https://evil.example', '//evil.example', 'javascript:alert(1)', '', undefined, 42, ['/a']])(
    'refuses %s and falls back to the dashboard',
    (value) => {
      expect(safeRedirect(value)).toBe('/dashboard')
    },
  )
})
