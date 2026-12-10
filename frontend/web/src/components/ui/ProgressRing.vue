<script setup lang="ts">
/** A circular progress indicator with the percentage in the middle, for dashboards and course cards. */
import { computed } from 'vue'

const props = withDefaults(defineProps<{ value: number; label: string; size?: number }>(), { size: 64 })

const percent = computed(() => Math.round(Math.min(Math.max(props.value, 0), 100)))
const radius = 15.9155 // circumference ≈ 100, so the dash length equals the percentage
const dash = computed(() => `${percent.value} 100`)
</script>

<template>
  <div
    role="progressbar"
    :aria-label="label"
    :aria-valuenow="percent"
    aria-valuemin="0"
    aria-valuemax="100"
    class="relative inline-grid place-items-center"
    :style="{ width: `${size}px`, height: `${size}px` }"
  >
    <svg viewBox="0 0 36 36" class="absolute inset-0 -rotate-90" aria-hidden="true">
      <circle cx="18" cy="18" :r="radius" fill="none" stroke="var(--es-surface-muted)" stroke-width="3.5" />
      <circle
        cx="18"
        cy="18"
        :r="radius"
        fill="none"
        stroke="var(--es-primary)"
        stroke-width="3.5"
        stroke-linecap="round"
        :stroke-dasharray="dash"
        class="drop-shadow-[0_0_3px_var(--es-primary)] transition-[stroke-dasharray] duration-500 ease-out motion-reduce:transition-none"
      />
    </svg>
    <span class="text-sm font-bold text-text" aria-hidden="true">{{
      $t('ui.percent', { value: percent })
    }}</span>
  </div>
</template>
