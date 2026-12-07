import { defineStore } from 'pinia'
import { ref, watch } from 'vue'

const STORAGE_KEY = 'es.preferences.largeText'

/** Storage can be unavailable (private windows, blocked site data); the setting then just isn't remembered. */
function readStored(): boolean {
  try {
    return globalThis.localStorage?.getItem(STORAGE_KEY) === 'true'
  } catch {
    return false
  }
}

function writeStored(value: boolean): void {
  try {
    globalThis.localStorage?.setItem(STORAGE_KEY, String(value))
  } catch {
    // Not remembered; the toggle still works for this visit.
  }
}

/**
 * Client-side UI preferences (Pinia is for client state only, CLAUDE.md). The larger-text setting is saved per
 * device and applied as a class on <html>, which scales every rem-based size (WCAG 1.4.4).
 */
export const usePreferencesStore = defineStore('preferences', () => {
  const largeText = ref(readStored())

  function apply(value: boolean): void {
    document.documentElement.classList.toggle('text-large', value)
  }

  watch(
    largeText,
    (value) => {
      apply(value)
      writeStored(value)
    },
    { immediate: true },
  )

  function toggleLargeText(): void {
    largeText.value = !largeText.value
  }

  return { largeText, toggleLargeText }
})
