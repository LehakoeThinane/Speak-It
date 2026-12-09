import type { RouteLocationNormalized, RouteLocationRaw } from 'vue-router'

import type { MeResponse } from '@/api'

declare module 'vue-router' {
  interface RouteMeta {
    /** Translation key for the page title. */
    titleKey?: string
    /** Signed-in users only; others go to sign-in and come back afterwards. */
    requiresAuth?: boolean
    /** Signed-out users only (sign-in, register); signed-in users go to their dashboard. */
    guestOnly?: boolean
    /** Guardian accounts only (adding children, resetting PINs). */
    requiresGuardian?: boolean
    /** Admins with a two-factor session only (course authoring). */
    requiresAdmin?: boolean
  }
}

export type GuardResult = true | RouteLocationRaw

/**
 * Decides whether a navigation may go ahead. Pure, so it is easy to test: the session is passed in.
 * The server still enforces every rule; guards only keep people out of pages that would fail.
 */
export function decide(to: RouteLocationNormalized, session: MeResponse | null): GuardResult {
  if (to.meta.guestOnly && session) {
    return { name: 'dashboard' }
  }

  if (to.meta.requiresAuth && !session) {
    return { name: 'sign-in', query: { redirect: to.fullPath } }
  }

  // Staff must sign in with two-factor before using anything else; until then only set-up is open to them.
  const staffNeedsTwoFactor = session?.user.kind === 'Staff' && !session.user.twoFactorSession
  if (staffNeedsTwoFactor && to.meta.requiresAuth && to.name !== 'two-factor-setup') {
    return { name: 'two-factor-setup' }
  }

  if (to.meta.requiresGuardian && session?.account?.type !== 'Guardian') {
    return { name: 'dashboard' }
  }

  if (to.meta.requiresAdmin && !isAdmin(session)) {
    return { name: 'dashboard' }
  }

  return true
}

/** An admin who signed in with two-factor: what the server's admin policy requires. */
export function isAdmin(session: MeResponse | null): boolean {
  return !!session && session.roles.includes('Admin') && session.user.twoFactorSession
}

/** Only same-app paths are allowed as a post-sign-in redirect (no open redirects). */
export function safeRedirect(value: unknown): string {
  return typeof value === 'string' && value.startsWith('/') && !value.startsWith('//') ? value : '/dashboard'
}
