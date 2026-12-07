<script setup lang="ts">
/** A message at the top of a form. Errors are announced immediately (role="alert"); success politely. */
withDefaults(defineProps<{ tone?: 'error' | 'success' | 'info' }>(), { tone: 'error' })
</script>

<template>
  <div
    :role="tone === 'error' ? 'alert' : 'status'"
    class="rounded border px-4 py-3"
    :class="{
      'border-red-300 bg-red-50 text-red-900': tone === 'error',
      'border-green-300 bg-green-50 text-green-900': tone === 'success',
      'border-blue-300 bg-blue-50 text-blue-900': tone === 'info',
    }"
  >
    <slot />
  </div>
</template>
