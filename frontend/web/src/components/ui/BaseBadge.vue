<script setup lang="ts">
/** A small status label. Tone is shown by colour and the text itself, never colour alone (WCAG 1.4.1). */
export type BadgeTone = 'neutral' | 'primary' | 'accent' | 'warm' | 'success' | 'danger' | 'info'

withDefaults(defineProps<{ tone?: BadgeTone }>(), { tone: 'neutral' })

const tones: Record<BadgeTone, string> = {
  neutral: 'border-border text-muted',
  primary: 'border-primary text-primary',
  accent: 'border-accent text-accent',
  warm: 'border-warm text-warm',
  success: 'border-success text-success',
  danger: 'border-danger text-danger',
  info: 'border-info text-info',
}
</script>

<template>
  <span
    :class="[
      tones[tone],
      'inline-flex items-center gap-1 rounded-full border bg-surface px-2.5 py-0.5 text-sm font-medium shadow-[inset_0_1px_0_var(--es-glass-edge)]',
    ]"
  >
    <slot />
  </span>
</template>
