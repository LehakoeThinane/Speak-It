<script setup lang="ts">
import { computed } from 'vue'

/**
 * A labelled input with its hint and errors wired up for screen readers (aria-describedby, aria-invalid).
 * Every field in the app goes through this, so accessibility is handled in one place.
 */
const props = withDefaults(
  defineProps<{
    id: string
    label: string
    type?: string
    autocomplete?: string
    inputmode?: 'text' | 'email' | 'numeric' | 'none'
    hint?: string
    errors?: string[]
    required?: boolean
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
    maxlength: undefined,
    min: undefined,
    max: undefined,
  },
)

const model = defineModel<string | number>({ required: true })

const hintId = computed(() => `${props.id}-hint`)
const errorId = computed(() => `${props.id}-error`)
const describedBy = computed(
  () =>
    [props.hint ? hintId.value : '', props.errors.length ? errorId.value : ''].filter(Boolean).join(' ') ||
    undefined,
)
</script>

<template>
  <div class="flex flex-col gap-1">
    <label :for="id" class="font-medium text-slate-900">{{ label }}</label>
    <p v-if="hint" :id="hintId" class="text-sm text-slate-600">{{ hint }}</p>
    <input
      :id="id"
      v-model="model"
      :type="type"
      :autocomplete="autocomplete"
      :inputmode="inputmode"
      :required="required"
      :maxlength="maxlength"
      :min="min"
      :max="max"
      :aria-invalid="errors.length > 0"
      :aria-describedby="describedBy"
      class="rounded border px-3 py-2 text-slate-900"
      :class="errors.length ? 'border-red-700' : 'border-slate-400'"
    />
    <ul v-if="errors.length" :id="errorId" class="text-sm text-red-700">
      <li v-for="error in errors" :key="error">{{ error }}</li>
    </ul>
  </div>
</template>
