<script setup lang="ts">
/**
 * A surface for grouped content. Solid by default (admin screens); `glass` frosts it for learner pages, and
 * `interactive` adds the lift-and-glow for cards that are links or contain one.
 */
withDefaults(defineProps<{ as?: string; padded?: boolean; glass?: boolean; interactive?: boolean }>(), {
  as: 'section',
  padded: true,
  glass: false,
  interactive: false,
})
</script>

<template>
  <component
    :is="as"
    :class="[
      padded ? 'p-5' : '',
      glass ? 'glass rounded-2xl' : 'rounded-lg border border-border bg-surface shadow-card dark:shadow-none',
      interactive ? 'glow-hover' : '',
      'text-text',
    ]"
  >
    <slot />
  </component>
</template>
