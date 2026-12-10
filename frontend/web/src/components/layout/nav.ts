import { computed } from 'vue'
import type { RouteLocationRaw } from 'vue-router'

import type { MeResponse } from '@/api'
import { useSession } from '@/api/session'
import { isAdmin } from '@/router/guards'

export type NavIcon = 'home' | 'courses' | 'learning' | 'admin'

export interface NavItem {
  key: string
  labelKey: string
  to: RouteLocationRaw
  icon: NavIcon
  /** Path prefixes that count as "this section", so a course page lights up Courses. */
  matches: string[]
}

/** The main sections for whoever is signed in. Staff get their tools; learners and account holders get learning. */
export function useNavItems() {
  const session = useSession()
  const me = computed(() => session.data.value ?? null)

  const items = computed<NavItem[]>(() => {
    if (!me.value) return []
    const home: NavItem = { key: 'home', labelKey: 'app.home', to: { name: 'dashboard' }, icon: 'home', matches: ['/dashboard'] }
    if (me.value.user.kind === 'Staff') {
      return isAdmin(me.value)
        ? [home, { key: 'admin', labelKey: 'app.adminCourses', to: { name: 'admin-courses' }, icon: 'admin', matches: ['/admin'] }]
        : [home]
    }
    return [
      home,
      { key: 'courses', labelKey: 'app.courses', to: { name: 'catalogue' }, icon: 'courses', matches: ['/courses'] },
      { key: 'learning', labelKey: 'app.myLearning', to: { name: 'my-learning' }, icon: 'learning', matches: ['/learn'] },
    ]
  })

  return { me, items }
}

export function isActive(item: NavItem, path: string): boolean {
  return item.matches.some((prefix) => path === prefix || path.startsWith(`${prefix}/`))
}

/** An adult or a child is their own (first) learner; guardians and staff go by their email. A child's account is their guardian's, so check the user kind too. Same rule as the dashboard. */
export function displayNameOf(me: MeResponse): string {
  const isGuardian = me.user.kind === 'Holder' && me.account?.type === 'Guardian'
  const self = me.user.kind === 'Staff' || isGuardian ? undefined : me.learners[0]
  return self?.displayName ?? me.user.email ?? me.user.userName
}
