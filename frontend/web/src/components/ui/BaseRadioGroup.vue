<script setup lang="ts" generic="T extends string">
import FieldErrors from './FieldErrors.vue'

/**
 * A fieldset of radio buttons. "card" layout shows each option as a large tappable card with a description
 * (used for choices like adult vs guardian account); "list" is a plain vertical list.
 */
export interface RadioOption<V extends string> {
  value: V
  label: string
  description?: string
}

withDefaults(
  defineProps<{
    name: string
    legend: string
    options: RadioOption<T>[]
    layout?: 'list' | 'card'
    errors?: string[]
    disabled?: boolean
  }>(),
  { layout: 'list', errors: () => [], disabled: false },
)

const model = defineModel<T>({ required: true })
</script>

<template>
  <fieldset :aria-describedby="errors.length ? `${name}-error` : undefined" class="flex flex-col gap-2">
    <legend class="mb-1.5 font-semibold text-text">{{ legend }}</legend>
    <div :class="layout === 'card' ? 'grid gap-3 sm:grid-cols-2' : 'flex flex-col gap-1'">
      <label
        v-for="option in options"
        :key="option.value"
        :for="`${name}-${option.value}`"
        :class="[
          'flex min-h-11 cursor-pointer items-start gap-3',
          layout === 'card'
            ? 'rounded-md border-2 bg-surface p-4 transition-colors duration-150 has-checked:border-primary has-focus-visible:outline-3 has-focus-visible:outline-focus'
            : 'items-center',
          layout === 'card' && model !== option.value ? 'border-border hover:border-muted' : '',
          disabled ? 'cursor-not-allowed opacity-60' : '',
        ]"
      >
        <input
          :id="`${name}-${option.value}`"
          v-model="model"
          type="radio"
          :name="name"
          :value="option.value"
          :disabled="disabled"
          :class="[
            'size-5 shrink-0 accent-[var(--es-primary)]',
            layout === 'card' ? 'mt-0.5 focus-visible:outline-none' : '',
          ]"
        />
        <span class="flex flex-col">
          <span :class="layout === 'card' ? 'font-semibold text-text' : 'text-text'">{{ option.label }}</span>
          <span v-if="option.description" class="text-sm text-muted">{{ option.description }}</span>
        </span>
      </label>
    </div>
    <FieldErrors :id="`${name}-error`" :errors="errors" />
  </fieldset>
</template>
