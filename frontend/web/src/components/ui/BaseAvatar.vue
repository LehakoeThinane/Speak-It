<script setup lang="ts">
/**
 * A person's initials on a colour picked from their name (stable per name), or a photo when given.
 * Decorative by default, since the name is usually shown next to it; pass labelled to announce the name.
 */
import { computed } from 'vue'

const props = withDefaults(
  defineProps<{ name: string; src?: string; size?: 'sm' | 'md' | 'lg'; labelled?: boolean }>(),
  { src: undefined, size: 'md', labelled: false },
)

/** First letter of up to two words. Punctuation is skipped, so "Thandi (demo adult)" gives "TD", not "T(". */
const initials = computed(() =>
  props.name
    .split(/\s+/)
    .map((part) => part.match(/\p{L}/u)?.[0])
    .filter((letter): letter is string => !!letter)
    .slice(0, 2)
    .map((letter) => letter.toLocaleUpperCase())
    .join(''),
)

// Only colours that keep white text at 4.5:1 or better.
const colours = ['#0e7490', '#be185d', '#b45309', '#15803d', '#334155']
const colour = computed(
  () => colours[[...props.name].reduce((sum, c) => sum + c.charCodeAt(0), 0) % colours.length],
)
const sizes = { sm: 'size-8 text-xs', md: 'size-11 text-sm', lg: 'size-16 text-xl' } as const
</script>

<template>
  <span
    :role="labelled ? 'img' : undefined"
    :aria-label="labelled ? name : undefined"
    :aria-hidden="labelled ? undefined : 'true'"
    :class="[
      sizes[size],
      'inline-grid shrink-0 place-items-center overflow-hidden rounded-full font-bold text-white',
    ]"
    :style="{ backgroundColor: src ? undefined : colour }"
  >
    <img v-if="src" :src="src" alt="" class="size-full object-cover" loading="lazy" />
    <template v-else>{{ initials }}</template>
  </span>
</template>
