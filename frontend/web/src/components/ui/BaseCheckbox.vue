<script setup lang="ts">
import FieldErrors from './FieldErrors.vue'
import { describedBy } from './fieldStyles'

/** A checkbox whose whole row (box + label) is a 44 px tap target. The label can be a slot for links. */
withDefaults(
  defineProps<{ id: string; label?: string; errors?: string[]; required?: boolean; disabled?: boolean }>(),
  { label: undefined, errors: () => [], required: false, disabled: false },
)

const model = defineModel<boolean>({ required: true })
</script>

<template>
  <div class="flex flex-col gap-1">
    <div class="flex min-h-11 items-center gap-3">
      <input
        :id="id"
        v-model="model"
        type="checkbox"
        :required="required"
        :disabled="disabled"
        :aria-invalid="errors.length > 0"
        :aria-describedby="describedBy(id, false, errors.length > 0)"
        class="size-5 shrink-0 cursor-pointer rounded accent-[var(--es-primary)] disabled:cursor-not-allowed"
      />
      <label :for="id" class="cursor-pointer text-text" :class="{ 'text-muted': disabled }">
        <slot>{{ label }}</slot>
      </label>
    </div>
    <FieldErrors :id="`${id}-error`" :errors="errors" />
  </div>
</template>
