import { ref, watch, type Ref } from 'vue'

export type Theme = 'light' | 'dark'

const theme: Ref<Theme> = ref('light')
let started = false

/**
 * Light/dark theme, applied as a class on <html>. Until the app pages are checked in dark mode, only the
 * /design-system page offers the toggle, and the choice is not saved (docs/ui-design-brief.md, defaults).
 */
export function useTheme(): { theme: Ref<Theme>; toggle: () => void } {
  if (!started) {
    started = true
    watch(theme, (value) => document.documentElement.classList.toggle('dark', value === 'dark'), {
      immediate: true,
    })
  }

  function toggle(): void {
    theme.value = theme.value === 'dark' ? 'light' : 'dark'
  }

  return { theme, toggle }
}
