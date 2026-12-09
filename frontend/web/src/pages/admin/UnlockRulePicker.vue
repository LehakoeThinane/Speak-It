<script setup lang="ts">
/**
 * Chooses when a learner may open an item (D6): from the start, after the previous item, or a number of days after
 * enrolment (1–365). Free-preview items ignore the rule, which the hint says.
 */
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'

import { UNLOCK_KINDS, type UnlockKind, type UnlockRule } from '@/api/catalogue'
import FormField from '@/components/FormField.vue'
import BaseRadioGroup from '@/components/ui/BaseRadioGroup.vue'

withDefaults(defineProps<{ id: string; errors?: string[]; freePreview?: boolean; disabled?: boolean }>(), {
  errors: () => [],
  freePreview: false,
  disabled: false,
})
const rule = defineModel<UnlockRule>({ required: true })

const { t } = useI18n()

const options = computed(() =>
  UNLOCK_KINDS.map((kind) => ({
    value: kind,
    label: t(`pages.admin.unlock.${kind}`),
    description: t(`pages.admin.unlock.${kind}Hint`),
  })),
)

const kind = computed<UnlockKind>({
  get: () => rule.value.kind as UnlockKind,
  set: (value) => {
    rule.value = { kind: value, days: value === 'AfterDays' ? (rule.value.days ?? 7) : null }
  },
})

const days = computed<string | number>({
  get: () => rule.value.days ?? '',
  set: (value) => {
    const parsed = Number.parseInt(String(value), 10)
    rule.value = { kind: 'AfterDays', days: Number.isNaN(parsed) ? null : parsed }
  },
})
</script>

<template>
  <div class="flex flex-col gap-3">
    <BaseRadioGroup
      v-model="kind"
      :name="id"
      :legend="t('pages.admin.unlock.legend')"
      :options="options"
      :errors="errors"
      :disabled="disabled"
    />
    <FormField
      v-if="kind === 'AfterDays'"
      :id="`${id}-days`"
      v-model="days"
      type="number"
      inputmode="numeric"
      :min="1"
      :max="365"
      :label="t('pages.admin.unlock.days')"
      :disabled="disabled"
      required
    />
    <p v-if="freePreview" class="text-sm text-muted">{{ t('pages.admin.unlock.previewIgnores') }}</p>
  </div>
</template>
