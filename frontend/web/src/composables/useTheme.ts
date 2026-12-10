import { computed, type WritableComputedRef } from 'vue'

import { usePreferencesStore } from '@/stores/preferences'

export type Theme = 'light' | 'dark'

/**
 * The current light/dark theme, for the /design-system page. The setting itself lives in the preferences store
 * (system, light or dark, saved per device); toggling here picks an explicit theme.
 */
export function useTheme(): { theme: WritableComputedRef<Theme>; toggle: () => void } {
  const preferences = usePreferencesStore()
  const theme = computed<Theme>({
    get: () => (preferences.isDark ? 'dark' : 'light'),
    set: (value) => preferences.setTheme(value),
  })

  function toggle(): void {
    theme.value = theme.value === 'dark' ? 'light' : 'dark'
  }

  return { theme, toggle }
}
