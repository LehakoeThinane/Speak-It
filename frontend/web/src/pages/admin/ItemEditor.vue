<script setup lang="ts">
/**
 * Adds or edits one lesson item. Only the fields that apply to the item's type are shown (graded for quizzes,
 * assignments and speaking; media for video and downloads; body for readings). Readings get a Write / Preview tab;
 * the preview is rendered by the server with the same sanitiser learners get, so what the admin sees is what ships.
 */
import { computed, reactive, ref } from 'vue'
import { useI18n } from 'vue-i18n'

import { api } from '@/api'
import {
  canBeGraded,
  hasBody,
  hasMedia,
  type ChangeResult,
  type LessonItem,
  type UnlockRule,
  type UpdateItemBody,
} from '@/api/catalogue'
import FormAlert from '@/components/FormAlert.vue'
import FormField from '@/components/FormField.vue'
import SubmitButton from '@/components/SubmitButton.vue'
import BaseCheckbox from '@/components/ui/BaseCheckbox.vue'
import BaseTabs from '@/components/ui/BaseTabs.vue'
import BaseTextarea from '@/components/ui/BaseTextarea.vue'

import UnlockRulePicker from './UnlockRulePicker.vue'
import VideoUploader from './VideoUploader.vue'

const props = withDefaults(
  defineProps<{
    /** The item's type (fixed once created). */
    type: string
    /** The item being edited; leave out to add a new one. */
    item?: LessonItem
    disabled?: boolean
    save: (body: UpdateItemBody) => Promise<ChangeResult>
  }>(),
  { item: undefined, disabled: false },
)
const emit = defineEmits<{ saved: [] }>()

const { t } = useI18n()

interface ItemForm {
  title: string
  estimatedMinutes: string | number
  dueOffsetDays: string | number
  isFreePreview: boolean
  isGraded: boolean
  unlockRule: UnlockRule
  mediaId: string
  bodyMarkdown: string
}

const form = reactive<ItemForm>({
  title: props.item?.title ?? '',
  estimatedMinutes: props.item?.estimatedMinutes ?? 10,
  dueOffsetDays: props.item?.dueOffsetDays ?? '',
  isFreePreview: props.item?.isFreePreview ?? false,
  isGraded: props.item?.isGraded ?? false,
  unlockRule: { ...(props.item?.unlockRule ?? { kind: 'Always', days: null }) },
  mediaId: props.item?.mediaId ?? '',
  bodyMarkdown: props.item?.bodyMarkdown ?? '',
})

const pending = ref(false)
const formError = ref<string | null>(null)
const fieldErrors = ref<Record<string, string[]>>({})

const tab = ref<'write' | 'preview'>('write')
const previewHtml = ref('')
const previewLoading = ref(false)

const id = computed(() => `item-${props.item?.id ?? 'new'}`)
const tabs = computed(() => [
  { value: 'write' as const, label: t('pages.admin.item.write') },
  { value: 'preview' as const, label: t('pages.admin.item.preview') },
])

function errorsFor(field: string): string[] {
  return (fieldErrors.value[field] ?? []).map((code) => t(`errors.${code}`, t('errors.generic')))
}

function toInt(value: string | number): number | null {
  const parsed = Number.parseInt(String(value), 10)
  return Number.isNaN(parsed) ? null : parsed
}

async function showPreview(): Promise<void> {
  previewLoading.value = true
  const { data } = await api.client.POST('/api/v1/catalogue/markdown-preview', {
    body: { markdown: form.bodyMarkdown },
  })
  previewHtml.value = data?.html ?? ''
  previewLoading.value = false
}

async function onTab(value: 'write' | 'preview'): Promise<void> {
  tab.value = value
  if (value === 'preview') await showPreview()
}

async function submit(): Promise<void> {
  pending.value = true
  formError.value = null
  fieldErrors.value = {}
  const result = await props.save({
    title: form.title.trim(),
    estimatedMinutes: toInt(form.estimatedMinutes) ?? 0,
    dueOffsetDays: toInt(form.dueOffsetDays),
    isFreePreview: form.isFreePreview,
    isGraded: canBeGraded(props.type) && form.isGraded,
    unlockRule: form.unlockRule,
    mediaId: hasMedia(props.type) && form.mediaId.trim() ? form.mediaId.trim() : null,
    bodyMarkdown: hasBody(props.type) ? form.bodyMarkdown : null,
  })
  pending.value = false
  if (result.ok) {
    emit('saved')
    return
  }
  fieldErrors.value = result.problem.fields
  formError.value = t(`errors.${result.problem.code}`, t('errors.generic'))
}
</script>

<template>
  <form class="flex flex-col gap-4" novalidate @submit.prevent="submit">
    <FormAlert v-if="formError">{{ formError }}</FormAlert>

    <p class="text-sm text-muted">
      {{ t('pages.admin.item.typeIs', { type: t(`pages.admin.itemTypes.${type}`) }) }}
    </p>

    <FormField
      :id="`${id}-title`"
      v-model="form.title"
      :label="t('pages.admin.item.title')"
      :maxlength="200"
      :errors="errorsFor('title')"
      :disabled="disabled"
      required
    />

    <div class="grid gap-4 sm:grid-cols-2">
      <FormField
        :id="`${id}-minutes`"
        v-model="form.estimatedMinutes"
        type="number"
        inputmode="numeric"
        :min="1"
        :max="600"
        :label="t('pages.admin.item.minutes')"
        :errors="errorsFor('estimatedMinutes')"
        :disabled="disabled"
        required
      />
      <FormField
        :id="`${id}-due`"
        v-model="form.dueOffsetDays"
        type="number"
        inputmode="numeric"
        :min="0"
        :max="365"
        :label="t('pages.admin.item.dueDays')"
        :hint="t('pages.admin.item.dueDaysHint')"
        :errors="errorsFor('dueOffsetDays')"
        :disabled="disabled"
      />
    </div>

    <BaseCheckbox
      :id="`${id}-preview`"
      v-model="form.isFreePreview"
      :label="t('pages.admin.item.freePreview')"
      :disabled="disabled"
    />
    <BaseCheckbox
      v-if="canBeGraded(type)"
      :id="`${id}-graded`"
      v-model="form.isGraded"
      :label="t('pages.admin.item.graded')"
      :disabled="disabled"
    />

    <UnlockRulePicker
      :id="`${id}-unlock`"
      v-model="form.unlockRule"
      :free-preview="form.isFreePreview"
      :errors="errorsFor('unlockRule')"
      :disabled="disabled"
    />

    <VideoUploader
      v-if="type === 'Video'"
      :id="`${id}-video`"
      v-model="form.mediaId"
      :title="form.title"
      :disabled="disabled"
    />
    <FormField
      v-else-if="hasMedia(type)"
      :id="`${id}-media`"
      v-model="form.mediaId"
      :label="t('pages.admin.item.mediaId')"
      :hint="t('pages.admin.item.mediaIdHint')"
      :errors="errorsFor('mediaId')"
      :disabled="disabled"
    />

    <BaseTabs
      v-if="hasBody(type)"
      :id="`${id}-body-tabs`"
      :model-value="tab"
      :label="t('pages.admin.item.body')"
      :tabs="tabs"
      @update:model-value="onTab"
    >
      <template #default="{ active }">
        <BaseTextarea
          v-if="active === 'write'"
          :id="`${id}-body`"
          v-model="form.bodyMarkdown"
          :rows="12"
          :label="t('pages.admin.item.body')"
          :hint="t('pages.admin.item.bodyHint')"
          :maxlength="50000"
          :errors="errorsFor('bodyMarkdown')"
          :disabled="disabled"
        />
        <p v-else-if="previewLoading" class="text-muted">{{ t('common.loading') }}</p>
        <p v-else-if="!previewHtml" class="text-muted">{{ t('pages.admin.item.previewEmpty') }}</p>
        <!-- The HTML comes from the server's Markdown renderer, which disables raw HTML and sanitises the output. -->
        <!-- eslint-disable-next-line vue/no-v-html -->
        <div v-else class="prose max-w-none" v-html="previewHtml" />
      </template>
    </BaseTabs>

    <div v-if="!disabled" class="flex justify-end">
      <SubmitButton
        :pending="pending"
        :label="item ? t('pages.admin.item.save') : t('pages.admin.item.add')"
        :pending-label="t('common.saving')"
      />
    </div>
  </form>
</template>
