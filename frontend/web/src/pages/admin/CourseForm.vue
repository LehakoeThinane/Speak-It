<script setup lang="ts">
/**
 * Course details: track, CEFR level, title, summary and (only when creating) the slug. The slug follows the
 * title until the admin edits it, and can never change after the course is created, so links keep working.
 */
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'

import { CEFR_LEVELS, useTracks } from '@/api/catalogue'
import FormAlert from '@/components/FormAlert.vue'
import FormField from '@/components/FormField.vue'
import SubmitButton from '@/components/SubmitButton.vue'
import BaseSelect from '@/components/ui/BaseSelect.vue'
import BaseTextarea from '@/components/ui/BaseTextarea.vue'
import { useForm } from '@/composables/useForm'

import { slugify, type CourseFormValues } from './slug'

const props = withDefaults(
  defineProps<{
    initial?: CourseFormValues
    creating?: boolean
    submitLabel: string
    save: (values: CourseFormValues) => Promise<{ response: Response; error?: unknown }>
  }>(),
  { initial: undefined, creating: false },
)
const emit = defineEmits<{ saved: [] }>()

const { t } = useI18n()
const form = useForm()
const tracks = useTracks()

const values = ref<CourseFormValues>(
  props.initial ? { ...props.initial } : { trackId: '', level: 'A1', slug: '', title: '', summary: '' },
)
const slugTouched = ref(false)

watch(
  () => values.value.title,
  (title) => {
    if (props.creating && !slugTouched.value) values.value.slug = slugify(title)
  },
)

const trackOptions = computed(() =>
  (tracks.data.value ?? []).map((track) => ({
    value: track.id,
    label: t(`pages.admin.tracks.${track.code}`),
  })),
)
const levelOptions = CEFR_LEVELS.map((level) => ({ value: level, label: level }))

async function submit(): Promise<void> {
  if (await form.run(() => props.save(values.value))) emit('saved')
}
</script>

<template>
  <form class="flex flex-col gap-4" novalidate @submit.prevent="submit">
    <FormAlert v-if="form.formError()">{{ form.formError() }}</FormAlert>

    <BaseSelect
      id="course-track"
      v-model="values.trackId"
      :label="$t('pages.admin.course.track')"
      :options="trackOptions"
      :placeholder="$t('pages.admin.course.chooseTrack')"
      :errors="form.fieldErrors('trackId')"
      required
    />
    <BaseSelect
      id="course-level"
      v-model="values.level"
      :label="$t('pages.admin.course.level')"
      :options="levelOptions"
      :errors="form.fieldErrors('level')"
      required
    />
    <FormField
      id="course-title"
      v-model="values.title"
      :label="$t('pages.admin.course.courseTitle')"
      :maxlength="200"
      :errors="form.fieldErrors('title')"
      required
    />
    <FormField
      v-if="creating"
      id="course-slug"
      v-model="values.slug"
      :label="$t('pages.admin.course.slug')"
      :hint="$t('pages.admin.course.slugHint')"
      :maxlength="100"
      :errors="form.fieldErrors('slug')"
      required
      @input="slugTouched = true"
    />
    <BaseTextarea
      id="course-summary"
      v-model="values.summary"
      :label="$t('pages.admin.course.summary')"
      :rows="3"
      :maxlength="2000"
      :errors="form.fieldErrors('summary')"
    />

    <SubmitButton :pending="form.pending.value" :label="submitLabel" :pending-label="$t('common.saving')" />
  </form>
</template>
