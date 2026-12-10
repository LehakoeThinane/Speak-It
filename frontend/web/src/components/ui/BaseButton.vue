<script setup lang="ts">
/**
 * The one button of the design system. Variants map to tokens; every size is at least 44 px tall (WCAG 2.5.8).
 * While loading it stays focusable, announces aria-busy and ignores clicks, so it can't be pressed twice.
 */
import { computed } from 'vue'

export type ButtonVariant = 'primary' | 'accent' | 'secondary' | 'ghost' | 'danger'
export type ButtonSize = 'md' | 'lg'

const props = withDefaults(
  defineProps<{
    variant?: ButtonVariant
    size?: ButtonSize
    type?: 'button' | 'submit' | 'reset'
    loading?: boolean
    loadingLabel?: string
    disabled?: boolean
    block?: boolean
  }>(),
  {
    variant: 'primary',
    size: 'md',
    type: 'button',
    loading: false,
    loadingLabel: undefined,
    disabled: false,
    block: false,
  },
)

const emit = defineEmits<{ click: [event: MouseEvent] }>()

const variants: Record<ButtonVariant, string> = {
  primary: 'bg-primary text-on-primary hover:bg-primary-hover hover:shadow-glow-primary focus-visible:shadow-glow-primary',
  accent: 'bg-accent text-on-accent hover:bg-accent-hover hover:shadow-glow-accent focus-visible:shadow-glow-accent',
  secondary: 'border border-border bg-surface text-text hover:bg-surface-muted',
  ghost: 'text-primary hover:bg-surface-muted',
  danger: 'bg-danger text-white hover:opacity-90 dark:text-slate-900',
}

const sizes: Record<ButtonSize, string> = {
  md: 'min-h-11 px-4 text-base',
  lg: 'min-h-12 px-6 text-lg',
}

const classes = computed(() => [
  'inline-flex items-center justify-center gap-2 rounded-lg font-semibold transition-[color,background-color,box-shadow,transform] duration-150 ease-out',
  // A small press so taps feel physical; off for people who ask for less motion.
  'enabled:active:scale-[0.97] motion-reduce:transform-none',
  'disabled:cursor-not-allowed disabled:opacity-50 aria-busy:cursor-progress',
  variants[props.variant],
  sizes[props.size],
  props.block ? 'w-full' : '',
])

function onClick(event: MouseEvent): void {
  if (props.loading) {
    event.preventDefault()
    return
  }
  emit('click', event)
}
</script>

<template>
  <button
    :type="type"
    :class="classes"
    :disabled="disabled"
    :aria-busy="loading || undefined"
    @click="onClick"
  >
    <span
      v-if="loading"
      class="size-4 animate-spin rounded-full border-2 border-current border-e-transparent"
      aria-hidden="true"
    />
    <span>
      <template v-if="loading && loadingLabel">{{ loadingLabel }}</template>
      <slot v-else />
    </span>
  </button>
</template>
