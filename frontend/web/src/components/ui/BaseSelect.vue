<script setup lang="ts">
import FieldErrors from './FieldErrors.vue'
import { controlClass, describedBy } from './fieldStyles'

/** A labelled native <select> (native for mobile pickers and screen readers), styled like the text fields. */
export interface SelectOption {
  value: string
  label: string
}

withDefaults(
  defineProps<{
    id: string
    label: string
    options: SelectOption[]
    placeholder?: string
    hint?: string
    errors?: string[]
    required?: boolean
    disabled?: boolean
    autocomplete?: string
  }>(),
  {
    placeholder: undefined,
    hint: undefined,
    errors: () => [],
    required: false,
    disabled: false,
    autocomplete: 'off',
  },
)

const model = defineModel<string>({ required: true })
</script>

<template>
  <div class="flex flex-col gap-1.5">
    <label :for="id" class="font-semibold text-text">{{ label }}</label>
    <p v-if="hint" :id="`${id}-hint`" class="text-sm text-muted">{{ hint }}</p>
    <select
      :id="id"
      v-model="model"
      :required="required"
      :disabled="disabled"
      :autocomplete="autocomplete"
      :aria-invalid="errors.length > 0"
      :aria-describedby="describedBy(id, !!hint, errors.length > 0)"
      :class="controlClass(errors.length > 0)"
    >
      <option v-if="placeholder" value="" disabled>{{ placeholder }}</option>
      <option v-for="option in options" :key="option.value" :value="option.value">{{ option.label }}</option>
    </select>
    <FieldErrors :id="`${id}-error`" :errors="errors" />
  </div>
</template>
