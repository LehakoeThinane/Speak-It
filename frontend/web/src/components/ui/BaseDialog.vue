<script setup lang="ts">
/**
 * Modal dialog or side drawer, built on the native <dialog> element: showModal() gives focus trapping, the
 * Escape key, an inert background and the top layer for free. Focus returns to the opener on close.
 */
import { onBeforeUnmount, ref, useId, watch } from 'vue'

import IconButton from './IconButton.vue'

const props = withDefaults(defineProps<{ title: string; variant?: 'modal' | 'drawer' }>(), {
  variant: 'modal',
})
const open = defineModel<boolean>('open', { required: true })

const dialog = ref<HTMLDialogElement>()
let opener: HTMLElement | null = null
const titleId = useId()

watch(
  [open, dialog],
  ([isOpen, el]) => {
    if (!el) return
    if (isOpen && !el.open) {
      opener = document.activeElement as HTMLElement | null
      el.showModal?.()
    } else if (!isOpen && el.open) {
      el.close()
    }
  },
  { immediate: true },
)

/** Fires for Escape, the close button and form method="dialog". */
function onClose(): void {
  open.value = false
  opener?.focus()
  opener = null
}

/** A click on the backdrop (the dialog element itself, outside the panel) closes it. */
function onBackdrop(event: MouseEvent): void {
  if (event.target === dialog.value) dialog.value?.close()
}

onBeforeUnmount(() => dialog.value?.open && dialog.value.close())

const panel = {
  modal: 'dialog-pop m-auto w-[min(32rem,calc(100%-2rem))] rounded-2xl',
  drawer: 'dialog-slide my-0 me-0 ms-auto h-full max-h-none w-[min(26rem,100%)] rounded-none rounded-s-2xl',
}[props.variant]
</script>

<template>
  <!-- Backdrop click is a mouse shortcut; keyboard users close with Escape (native) or the close button. -->
  <!-- eslint-disable-next-line vuejs-accessibility/click-events-have-key-events, vuejs-accessibility/no-static-element-interactions -->
  <dialog
    ref="dialog"
    :aria-labelledby="titleId"
    :class="[panel, 'glass-strong p-0 text-text shadow-overlay backdrop:bg-slate-950/40 backdrop:backdrop-blur-sm']"
    @close="onClose"
    @click="onBackdrop"
  >
    <div class="flex h-full flex-col">
      <header class="flex items-center justify-between gap-4 border-b border-border/60 px-5 py-3">
        <h2 :id="titleId" class="text-lg font-semibold">{{ title }}</h2>
        <IconButton :label="$t('ui.close')" @click="dialog?.close()">
          <svg viewBox="0 0 20 20" fill="currentColor" class="size-5" aria-hidden="true">
            <path
              d="M6.28 5.22a.75.75 0 0 0-1.06 1.06L8.94 10l-3.72 3.72a.75.75 0 1 0 1.06 1.06L10 11.06l3.72 3.72a.75.75 0 1 0 1.06-1.06L11.06 10l3.72-3.72a.75.75 0 0 0-1.06-1.06L10 8.94 6.28 5.22Z"
            />
          </svg>
        </IconButton>
      </header>
      <div class="flex-1 overflow-y-auto px-5 py-4"><slot /></div>
      <footer v-if="$slots.footer" class="flex flex-wrap justify-end gap-2 border-t border-border/60 px-5 py-3">
        <slot name="footer" />
      </footer>
    </div>
  </dialog>
</template>
