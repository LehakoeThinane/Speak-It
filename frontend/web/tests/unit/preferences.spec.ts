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
