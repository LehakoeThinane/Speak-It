<script setup lang="ts">
/** A surface for grouped content. Shadow in light mode; in dark mode the border does the work. */
withDefaults(defineProps<{ as?: string; padded?: boolean }>(), { as: 'section', padded: true })
</script>

<template>
  <component
    :is="as"
    :class="[
      padded ? 'p-5' : '',
      'rounded-lg border border-border bg-surface text-text shadow-card dark:shadow-none',
    ]"
  >
    <slot />
  </component>
</template>
