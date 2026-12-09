import { describe, expect, it } from 'vitest'
import type { RouteLocationNormalized, RouteMeta } from 'vue-router'

import type { MeResponse } from '@/api'
import { decide, isAdmin, safeRedirect } from '@/router/guards'

function route(meta: RouteMeta, fullPath = '/somewhere'): RouteLocationNormalized {
  return { meta, fullPath } as RouteLocationNormalized
}

function session(accountType: 'Adult' | 'Guardian' | null, twoFactorSession = true): MeResponse {
  return {
    user: {
      id: 'u1',
      kind: accountType ? 'Holder' : 'Staff',
      email: 'a@example.com',
      userName: 'a@example.com',
      twoFactorEnabled: twoFactorSession,
      twoFactorSession,
    },
    account: accountType ? { id: 'a1', type: accountType, countryCode: 'ZA', preferredLanguage: 'en' } : null,
    learners: [],
    roles: [],
  }
}

function staff(roles: string[], twoFactorSession = true): MeResponse {
  return { ...session(null, twoFactorSession), roles }
}

describe('admin pages', () => {
  it('counts only admins with a two-factor session as admins', () => {
    expect(isAdmin(staff(['Admin']))).toBe(true)
    expect(isAdmin(staff(['Admin', 'Tutor']))).toBe(true)
    expect(isAdmin(staff(['Admin'], false))).toBe(false)
    expect(isAdmin(staff(['Tutor']))).toBe(false)
    expect(isAdmin(null)).toBe(false)
  })

  it('sends tutors and learners from admin pages to their dashboard', () => {
    const admin = route({ requiresAuth: true, requiresAdmin: true })
    expect(decide(admin, staff(['Admin']))).toBe(true)
    expect(decide(admin, staff(['Tutor']))).toEqual({ name: 'dashboard' })
    expect(decide(admin, session('Adult'))).toEqual({ name: 'dashboard' })
  })

  it('sends admins without a two-factor session to set-up first', () => {
    expect(decide(route({ requiresAuth: true, requiresAdmin: true }), staff(['Admin'], false))).toEqual({
      name: 'two-factor-setup',
    })
  })
})

describe('route guards', () => {
  it('sends staff without a two-factor session to two-factor set-up', () => {
    expect(decide(route({ requiresAuth: true }), session(null, false))).toEqual({ name: 'two-factor-setup' })
  })

  it('lets staff without a two-factor session open set-up and public pages', () => {
    const setup = { ...route({ requiresAuth: true }), name: 'two-factor-setup' } as RouteLocationNormalized
    expect(decide(setup, session(null, false))).toBe(true)
    expect(decide(route({}), session(null, false))).toBe(true)
  })

  it('never sends learners to two-factor set-up', () => {
    expect(decide(route({ requiresAuth: true }), session('Adult', false))).toBe(true)
  })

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
