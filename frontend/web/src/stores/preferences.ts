import { defineStore } from 'pinia'
import { computed, ref, watch } from 'vue'

const LARGE_TEXT_KEY = 'es.preferences.largeText'
const THEME_KEY = 'es.preferences.theme' // also read by public/theme-init.js before the app loads

/** "system" follows the device's light or dark setting. */
export type ThemeChoice = 'system' | 'light' | 'dark'

/** Storage can be unavailable (private windows, blocked site data); the setting then just isn't remembered. */
function read(key: string): string | null {
  try {
    return globalThis.localStorage?.getItem(key) ?? null
  } catch {
    return null
  }
}

function write(key: string, value: string): void {
  try {
    globalThis.localStorage?.setItem(key, value)
  } catch {
    // Not remembered; the setting still works for this visit.
  }
}

function readTheme(): ThemeChoice {
  const value = read(THEME_KEY)
  return value === 'light' || value === 'dark' ? value : 'system'
}

/**
 * Client-side UI preferences (Pinia is for client state only, CLAUDE.md), saved per device and applied as classes
 * on <html>: `text-large` scales every rem-based size (WCAG 1.4.4); `dark` switches the theme.
 */
export const usePreferencesStore = defineStore('preferences', () => {
  const largeText = ref(read(LARGE_TEXT_KEY) === 'true')
  const theme = ref<ThemeChoice>(readTheme())
  const systemDark = ref(false)

  const media = globalThis.matchMedia?.('(prefers-color-scheme: dark)')
  if (media) {
    systemDark.value = media.matches
    media.addEventListener?.('change', (event) => (systemDark.value = event.matches))
  }

  const isDark = computed(() => theme.value === 'dark' || (theme.value === 'system' && systemDark.value))

  watch(
    largeText,
    (value) => {
      document.documentElement.classList.toggle('text-large', value)
      write(LARGE_TEXT_KEY, String(value))
    },
    { immediate: true },
  )

  watch(isDark, (value) => document.documentElement.classList.toggle('dark', value), { immediate: true })
  watch(theme, (value) => write(THEME_KEY, value))

  function toggleLargeText(): void {
    largeText.value = !largeText.value
  }

  function setTheme(value: ThemeChoice): void {
    theme.value = value
  }

  return { largeText, toggleLargeText, theme, isDark, setTheme }
})
