import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { nextTick } from 'vue'

import { usePreferencesStore } from '@/stores/preferences'

describe('larger-text preference', () => {
  beforeEach(() => {
    localStorage.clear()
    document.documentElement.className = ''
    setActivePinia(createPinia())
  })

  it('is off by default', () => {
    const store = usePreferencesStore()

    expect(store.largeText).toBe(false)
    expect(document.documentElement.classList.contains('text-large')).toBe(false)
  })

  it('applies the class and remembers the choice on this device', async () => {
    usePreferencesStore().toggleLargeText()
    await nextTick()

    expect(document.documentElement.classList.contains('text-large')).toBe(true)
    expect(localStorage.getItem('es.preferences.largeText')).toBe('true')

    setActivePinia(createPinia())
    expect(usePreferencesStore().largeText).toBe(true)
  })

  it('still works when storage is unavailable', async () => {
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => {
      throw new Error('blocked')
    })
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new Error('blocked')
    })

    const store = usePreferencesStore()
    store.toggleLargeText()
    await nextTick()

    expect(store.largeText).toBe(true)
    expect(document.documentElement.classList.contains('text-large')).toBe(true)
  })
})

describe('theme preference', () => {
  let systemDark = false
  let listener: ((event: { matches: boolean }) => void) | undefined

  beforeEach(() => {
    localStorage.clear()
    document.documentElement.className = ''
    systemDark = false
    listener = undefined
    vi.restoreAllMocks()
    vi.stubGlobal('matchMedia', () => ({
      get matches() {
        return systemDark
      },
      addEventListener: (_: string, fn: (event: { matches: boolean }) => void) => (listener = fn),
    }))
    setActivePinia(createPinia())
  })

  it('follows the device setting by default, including when it changes', async () => {
    systemDark = true
    const store = usePreferencesStore()

    expect(store.theme).toBe('system')
    expect(document.documentElement.classList.contains('dark')).toBe(true)

    listener?.({ matches: false })
    await nextTick()
    expect(document.documentElement.classList.contains('dark')).toBe(false)
  })

  it('an explicit choice wins over the device and is remembered', async () => {
    systemDark = true
    usePreferencesStore().setTheme('light')
    await nextTick()

    expect(document.documentElement.classList.contains('dark')).toBe(false)
    expect(localStorage.getItem('es.preferences.theme')).toBe('light')

    setActivePinia(createPinia())
    expect(usePreferencesStore().theme).toBe('light')
  })

  it('ignores an unknown saved value', () => {
    localStorage.setItem('es.preferences.theme', 'purple')

    expect(usePreferencesStore().theme).toBe('system')
  })
})
