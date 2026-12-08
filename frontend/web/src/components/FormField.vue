<script setup lang="ts">
import FieldErrors from '@/components/ui/FieldErrors.vue'
import { controlClass, describedBy } from '@/components/ui/fieldStyles'

/**
 * A labelled input with its hint and errors wired up for screen readers (aria-describedby, aria-invalid).
 * Every text field in the app goes through this, so accessibility is handled in one place.
 */
withDefaults(
  defineProps<{
    id: string
    label: string
    type?: string
    autocomplete?: string
    inputmode?: 'text' | 'email' | 'numeric' | 'none'
    hint?: string
    errors?: string[]
    required?: boolean
    disabled?: boolean
    maxlength?: number
    min?: number
    max?: number
  }>(),
  {
    type: 'text',
    autocomplete: 'off',
    inputmode: undefined,
    hint: undefined,
    errors: () => [],
    required: false,
    disabled: false,
    maxlength: undefined,
    min: undefined,
    max: undefined,
  },
)

const model = defineModel<string | number>({ required: true })
</script>

<template>
  <div class="flex flex-col gap-1.5">
    <label :for="id" class="font-semibold text-text">{{ label }}</label>
    <p v-if="hint" :id="`${id}-hint`" class="text-sm text-muted">{{ hint }}</p>
    <input
      :id="id"
      v-model="model"
      :type="type"
      :autocomplete="autocomplete"
      :inputmode="inputmode"
      :required="required"
      :disabled="disabled"
      :maxlength="maxlength"
      :min="min"
      :max="max"
      :aria-invalid="errors.length > 0"
      :aria-describedby="describedBy(id, !!hint, errors.length > 0)"
      :class="controlClass(errors.length > 0)"
    />
    <FieldErrors :id="`${id}-error`" :errors="errors" />
  </div>
</template>
