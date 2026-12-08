<script setup lang="ts">
/**
 * Renders the toasts from useToast in a live region placed once in App.vue. Polite for success and info,
 * assertive for errors; errors stay until dismissed.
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

const tones = { success: 'border-s-success', info: 'border-s-info', error: 'border-s-danger' } as const
</script>

<template>
  <div
    class="pointer-events-none fixed inset-x-0 bottom-0 z-50 flex flex-col items-center gap-2 p-4 sm:items-end"
  >
    <template v-for="group in groups" :key="group.live">
      <ul :aria-live="group.live" class="flex w-full max-w-sm flex-col gap-2">
        <li
          v-for="toast in group.list"
          :key="toast.id"
          :class="[
            tones[toast.tone],
            'pointer-events-auto flex items-center gap-3 rounded-md border border-s-4 border-border bg-surface py-2 ps-4 pe-1 text-text shadow-overlay',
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
      </ul>
    </template>
  </div>
</template>
