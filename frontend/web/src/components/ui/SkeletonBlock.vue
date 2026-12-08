<script setup lang="ts">
/** A grey placeholder shaped like the content that is loading. It pulses unless reduced motion is on. */
withDefaults(defineProps<{ lines?: number; shape?: 'text' | 'block' | 'circle' }>(), {
  lines: 1,
  shape: 'text',
})
</script>

<template>
  <div aria-hidden="true" class="flex flex-col gap-2">
    <template v-if="shape === 'text'">
      <div
        v-for="line in lines"
        :key="line"
        class="h-4 animate-pulse rounded bg-surface-muted"
        :class="line === lines && lines > 1 ? 'w-2/3' : 'w-full'"
      />
    </template>
    <div v-else-if="shape === 'circle'" class="size-11 animate-pulse rounded-full bg-surface-muted" />
    <div v-else class="h-32 w-full animate-pulse rounded-lg bg-surface-muted" />
  </div>
</template>
