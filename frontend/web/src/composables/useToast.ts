import { readonly, ref, type DeepReadonly, type Ref } from 'vue'

export type ToastTone = 'success' | 'info' | 'error'

export interface Toast {
  id: number
  message: string
  tone: ToastTone
}

const toasts = ref<Toast[]>([])
let nextId = 1

/**
 * App-wide toasts (client UI state, so a module-level ref rather than server state). Messages stay at least
 * 6 seconds (WCAG 2.2.1 allows dismissing; we never hide important errors automatically).
 */
export function useToast(): {
  toasts: Readonly<Ref<DeepReadonly<Toast[]>>>
  show: (message: string, tone?: ToastTone, ms?: number) => number
  dismiss: (id: number) => void
} {
  function dismiss(id: number): void {
    toasts.value = toasts.value.filter((t) => t.id !== id)
  }

  function show(message: string, tone: ToastTone = 'success', ms = 6000): number {
    const id = nextId++
    toasts.value = [...toasts.value, { id, message, tone }]
    if (tone !== 'error') setTimeout(() => dismiss(id), Math.max(ms, 6000))
    return id
  }

  return { toasts: readonly(toasts), show, dismiss }
}
