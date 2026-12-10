<script setup lang="ts">
/**
 * Renders the toasts from useToast in a live region placed once in App.vue. Polite for success and info,
 * assertive for errors; errors stay until dismissed. Phones show them under the header, clear of the tab bar and the
 * lesson action bar at the bottom; wider screens use the bottom end corner.
 */
import { computed } from 'vue'

import { useToast } from '@/composables/useToast'

import IconButton from './IconButton.vue'

const { toasts, dismiss } = useToast()
const polite = computed(() => toasts.value.filter((t) => t.tone !== 'error'))
const urgent = computed(() => toasts.value.filter((t) => t.tone === 'error'))

const groups = computed(() => [
  { list: urgent.value, live: 'assertive' as const },
  { list: polite.value, live: 'polite' as const },
])

const tones = {
  success: 'border-s-success shadow-glow-success',
  info: 'border-s-info',
  error: 'border-s-danger',
} as const
</script>

<template>
  <div
    class="pointer-events-none fixed inset-x-0 top-[calc(3.75rem+env(safe-area-inset-top))] z-50 flex flex-col items-center gap-2 p-3 sm:top-auto sm:bottom-0 sm:items-end sm:p-4"
  >
    <template v-for="group in groups" :key="group.live">
      <TransitionGroup
        tag="ul"
        :aria-live="group.live"
        class="flex w-full max-w-sm flex-col gap-2"
        enter-from-class="opacity-0 max-sm:-translate-y-2 sm:translate-y-2"
        leave-to-class="opacity-0"
        enter-active-class="transition duration-200 ease-out motion-reduce:transition-none"
        leave-active-class="transition duration-150 motion-reduce:transition-none"
      >
        <li
          v-for="toast in group.list"
          :key="toast.id"
          :class="[
            tones[toast.tone],
            'glass-strong pointer-events-auto flex items-center gap-3 rounded-xl border-s-4 py-2 ps-4 pe-1 text-text',
          ]"
        >
          <p class="flex-1">{{ toast.message }}</p>
          <IconButton :label="$t('ui.dismiss')" @click="dismiss(toast.id)">
            <svg viewBox="0 0 20 20" fill="currentColor" class="size-4" aria-hidden="true">
              <path
                d="M6.28 5.22a.75.75 0 0 0-1.06 1.06L8.94 10l-3.72 3.72a.75.75 0 1 0 1.06 1.06L10 11.06l3.72 3.72a.75.75 0 1 0 1.06-1.06L11.06 10l3.72-3.72a.75.75 0 0 0-1.06-1.06L10 8.94 6.28 5.22Z"
              />
            </svg>
          </IconButton>
        </li>
      </TransitionGroup>
    </template>
  </div>
</template>
