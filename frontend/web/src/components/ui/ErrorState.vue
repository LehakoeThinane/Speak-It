<script setup lang="ts">
/** Shown when content failed to load. Calm wording and a retry button; announced as an alert. */
import BaseButton from './BaseButton.vue'

withDefaults(defineProps<{ title?: string; body?: string; retryable?: boolean }>(), {
  title: undefined,
  body: undefined,
  retryable: true,
})
defineEmits<{ retry: [] }>()
</script>

<template>
  <div
    role="alert"
    class="flex flex-col items-center gap-3 rounded-lg border border-border bg-surface px-6 py-10 text-center"
  >
    <svg
      viewBox="0 0 24 24"
      fill="none"
      stroke="var(--es-danger)"
      stroke-width="2"
      class="size-10"
      aria-hidden="true"
    >
      <circle cx="12" cy="12" r="9" />
      <path d="M12 7v6M12 16.5v.5" stroke-linecap="round" />
    </svg>
    <h3 class="text-lg font-semibold text-text">{{ title ?? $t('ui.errorTitle') }}</h3>
    <p class="max-w-sm text-muted">{{ body ?? $t('ui.errorBody') }}</p>
    <BaseButton v-if="retryable" variant="secondary" @click="$emit('retry')">{{ $t('ui.retry') }}</BaseButton>
  </div>
</template>
