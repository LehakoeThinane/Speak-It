<script setup lang="ts">
/** A labelled progress bar (role="progressbar"). The value is also shown as text, never by the bar alone. */
import { computed } from 'vue'

const props = withDefaults(
  defineProps<{
    value: number
    max?: number
    label: string
    tone?: 'primary' | 'warm' | 'success'
    showValue?: boolean
  }>(),
  { max: 100, tone: 'primary', showValue: true },
)

const percent = computed(() => Math.round((Math.min(Math.max(props.value, 0), props.max) / props.max) * 100))
/** The fill glows a little in its own colour, so progress reads as "lit". */
const fills = {
  primary: 'bg-primary shadow-[0_0_10px_var(--es-primary)]',
  warm: 'bg-warm-fill shadow-[0_0_10px_var(--es-warm-fill)]',
  success: 'bg-success shadow-glow-success',
} as const
</script>

<template>
  <div class="flex flex-col gap-1.5">
    <div class="flex items-baseline justify-between gap-2 text-sm">
      <span class="font-medium text-text">{{ label }}</span>
      <span v-if="showValue" class="text-muted" aria-hidden="true">{{
        $t('ui.percent', { value: percent })
      }}</span>
    </div>
    <div
      role="progressbar"
      :aria-label="label"
      :aria-valuenow="percent"
      aria-valuemin="0"
      aria-valuemax="100"
      class="h-2.5 overflow-hidden rounded-full bg-surface-muted ring-1 ring-border ring-inset"
    >
      <div
        :class="[fills[tone], 'h-full rounded-full transition-[width] duration-500 ease-out motion-reduce:transition-none']"
        :style="{ width: `${percent}%` }"
      />
    </div>
  </div>
</template>
