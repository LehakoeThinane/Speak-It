import { onBeforeUnmount, ref, type Ref } from 'vue'

/** Whether a CSS media query matches, kept up to date as the window changes. False where matchMedia is missing. */
export function useMediaQuery(query: string): Ref<boolean> {
  const list = globalThis.matchMedia?.(query)
  const matches = ref(list?.matches ?? false)
  const onChange = (event: MediaQueryListEvent) => (matches.value = event.matches)
  list?.addEventListener?.('change', onChange)
  onBeforeUnmount(() => list?.removeEventListener?.('change', onChange))
  return matches
}
