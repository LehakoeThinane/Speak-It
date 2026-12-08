<script setup lang="ts">
/** A square 44 px button holding only an icon. The label is required, because there is no visible text. */
withDefaults(
  defineProps<{
    label: string
    variant?: 'ghost' | 'secondary' | 'primary'
    disabled?: boolean
    pressed?: boolean
  }>(),
  { variant: 'ghost', disabled: false, pressed: undefined },
)
defineEmits<{ click: [event: MouseEvent] }>()

const variants = {
  ghost: 'text-text hover:bg-surface-muted',
  secondary: 'border border-border bg-surface text-text hover:bg-surface-muted',
  primary: 'bg-primary text-on-primary hover:bg-primary-hover',
} as const
</script>

<template>
  <button
    type="button"
    :aria-label="label"
    :aria-pressed="pressed"
    :title="label"
    :disabled="disabled"
    :class="[
      variants[variant],
      'inline-grid size-11 shrink-0 place-items-center rounded-md transition-colors duration-150 disabled:cursor-not-allowed disabled:opacity-50',
    ]"
    @click="$emit('click', $event)"
  >
    <slot />
  </button>
</template>
