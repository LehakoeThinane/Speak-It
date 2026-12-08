<script setup lang="ts">
import { computed } from 'vue'

import FieldErrors from './FieldErrors.vue'
import { controlClass, describedBy } from './fieldStyles'

/** A labelled multi-line field with an optional live character count (announced politely). */
const props = withDefaults(
  defineProps<{
    id: string
    label: string
    rows?: number
    maxlength?: number
    hint?: string
    errors?: string[]
    required?: boolean
    disabled?: boolean
  }>(),
  { rows: 4, maxlength: undefined, hint: undefined, errors: () => [], required: false, disabled: false },
)

const model = defineModel<string>({ required: true })
const remaining = computed(() =>
  props.maxlength === undefined ? undefined : props.maxlength - model.value.length,
)
</script>

<template>
  <div class="flex flex-col gap-1.5">
    <label :for="id" class="font-semibold text-text">{{ label }}</label>
    <p v-if="hint" :id="`${id}-hint`" class="text-sm text-muted">{{ hint }}</p>
    <textarea
      :id="id"
      v-model="model"
      :rows="rows"
      :maxlength="maxlength"
      :required="required"
      :disabled="disabled"
      :aria-invalid="errors.length > 0"
      :aria-describedby="describedBy(id, !!hint, errors.length > 0)"
      :class="controlClass(errors.length > 0)"
    />
    <p v-if="remaining !== undefined" class="text-end text-sm text-muted" aria-live="polite">
      {{ $t('ui.charactersLeft', { count: remaining }) }}
    </p>
    <FieldErrors :id="`${id}-error`" :errors="errors" />
  </div>
</template>
