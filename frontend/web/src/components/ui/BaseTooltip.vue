<script setup lang="ts">
/**
 * A short hint shown on hover and on keyboard focus (WCAG 1.4.13): it stays while the pointer is over it, and
 * Escape hides it. Supplementary only: the trigger must make sense without it.
 */
import { ref, useId } from 'vue'

defineProps<{ text: string }>()

const visible = ref(false)
const id = useId()

function onKey(event: KeyboardEvent): void {
  if (event.key === 'Escape') visible.value = false
}
</script>

<template>
  <!-- Hover is an extra; the same tip opens on keyboard focus (focusin) and closes on Escape. -->
  <!-- eslint-disable-next-line vuejs-accessibility/no-static-element-interactions -->
  <span
    class="relative inline-flex"
    @mouseenter="visible = true"
    @mouseleave="visible = false"
    @focusin="visible = true"
    @focusout="visible = false"
    @keydown="onKey"
  >
    <slot :describedby="id" />
    <span
      v-show="visible"
      :id="id"
      role="tooltip"
      class="absolute bottom-full start-1/2 z-40 mb-2 w-max max-w-xs -translate-x-1/2 rounded-md bg-header px-2.5 py-1.5 text-sm text-on-header shadow-overlay rtl:translate-x-1/2"
    >
      {{ text }}
    </span>
  </span>
</template>
