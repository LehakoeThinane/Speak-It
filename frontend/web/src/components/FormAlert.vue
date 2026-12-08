<script setup lang="ts">
/** A message at the top of a form. Errors are announced immediately (role="alert"); others politely. */
withDefaults(defineProps<{ tone?: 'error' | 'success' | 'info' }>(), { tone: 'error' })

const tones = {
  error: 'border-danger text-danger',
  success: 'border-success text-success',
  info: 'border-info text-info',
} as const
</script>

<template>
  <div
    :role="tone === 'error' ? 'alert' : 'status'"
    :class="[tones[tone], 'rounded-md border border-s-4 bg-surface px-4 py-3 font-medium']"
  >
    <div class="text-text">
      <slot />
    </div>
  </div>
</template>
