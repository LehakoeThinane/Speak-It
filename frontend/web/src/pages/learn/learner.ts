import { computed } from 'vue'
import type { useI18n } from 'vue-i18n'

import { useSession } from '@/api/session'

/** Track colour classes, written out in full so Tailwind keeps them. */
const TRACK_FILL: Record<string, string> = {
  kids: 'bg-track-kids',
  teens: 'bg-track-teens',
  adults: 'bg-track-adults',
}

type Translate = ReturnType<typeof useI18n>['t']

/** "About 45 minutes", "About 1 hour" or "About 2 h 30 min". */
export function studyTime(t: Translate, minutes: number): string {
  if (minutes < 60) return t('pages.catalogue.aboutMinutes', minutes)
  const hours = Math.floor(minutes / 60)
  if (minutes % 60 === 0) return t('pages.catalogue.aboutWholeHours', hours)
  return t('pages.catalogue.aboutHours', { hours, minutes: minutes % 60 })
}

export const trackFill = (code: string): string => TRACK_FILL[code] ?? 'bg-primary'

/** Who is looking: the account holder (adult or guardian) may start trials; a child can only learn. */
export function useLearnerRole() {
  const session = useSession()
  const me = computed(() => session.data.value ?? null)
  const isHolder = computed(() => me.value?.user.kind === 'Holder')
  const isGuardian = computed(() => me.value?.user.kind === 'Holder' && me.value.account?.type === 'Guardian')
  const learners = computed(() => me.value?.learners ?? [])

  function learnerName(learnerId: string): string {
    return learners.value.find((l) => l.id === learnerId)?.displayName ?? ''
  }

  return { me, isHolder, isGuardian, learners, learnerName }
}

/** The lesson to pick up: the first open one not yet done, or null when every open lesson is done. */
export function nextLesson<T extends { id: string; access: string }>(
  modules: readonly { items: readonly T[] }[],
  isDone: (id: string) => boolean,
): T | null {
  return modules.flatMap((m) => m.items).find((i) => i.access !== 'Locked' && !isDone(i.id)) ?? null
}
