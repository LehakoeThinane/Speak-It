<script setup lang="ts">
/**
 * The review workflow for a version (D7): a ready draft is sent for review; a reviewer publishes it or sends it
 * back with a comment; a published version can be retired. The checklist comes from the version's problems, and
 * the server checks everything again, so a stale screen can never publish something that isn't ready.
 */
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'

import { api } from '@/api'
import { useVersionChange, type CourseVersion } from '@/api/catalogue'
import FormAlert from '@/components/FormAlert.vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import BaseCard from '@/components/ui/BaseCard.vue'
import BaseDialog from '@/components/ui/BaseDialog.vue'
import BaseTextarea from '@/components/ui/BaseTextarea.vue'
import { useToast } from '@/composables/useToast'

const props = defineProps<{ version: CourseVersion }>()

const { t, d } = useI18n()
const toast = useToast()
const change = useVersionChange()

const busy = ref(false)
const error = ref<string | null>(null)
const comment = ref('')
const returning = ref(false)
const retiring = ref(false)

const problemCount = computed(() =>
  Object.values(props.version.problems).reduce((n, codes) => n + codes.length, 0),
)
const path = computed(() => ({ params: { path: { versionId: props.version.id } } }))

type Step = 'submit' | 'publish' | 'return' | 'retire'

async function act(step: Step): Promise<boolean> {
  busy.value = true
  error.value = null
  const result = await change(props.version, (headers) => {
    switch (step) {
      case 'submit':
        return api.client.POST('/api/v1/catalogue/versions/{versionId}/submit', { ...path.value, headers })
      case 'publish':
        return api.client.POST('/api/v1/catalogue/versions/{versionId}/publish', { ...path.value, headers })
      case 'retire':
        return api.client.POST('/api/v1/catalogue/versions/{versionId}/retire', { ...path.value, headers })
      case 'return':
        return api.client.POST('/api/v1/catalogue/versions/{versionId}/return', {
          ...path.value,
          body: { comment: comment.value.trim() },
          headers,
        })
    }
  })
  busy.value = false
  if (result.ok) {
    toast.show(t(`pages.admin.review.done.${step}`))
    return true
  }
  error.value = t(`errors.${result.problem.code}`, t('errors.generic'))
  return false
}

async function sendBack(): Promise<void> {
  if (await act('return')) {
    returning.value = false
    comment.value = ''
  }
}

async function retire(): Promise<void> {
  if (await act('retire')) retiring.value = false
}
</script>

<template>
  <BaseCard>
    <section aria-labelledby="review-heading" class="flex flex-col gap-3">
      <h2 id="review-heading" class="text-lg font-semibold">{{ t('pages.admin.review.heading') }}</h2>
      <FormAlert v-if="error">{{ error }}</FormAlert>

      <template v-if="version.status === 'Draft'">
        <FormAlert v-if="version.reviewComment" tone="info">
          <span class="font-semibold">{{ t('pages.admin.review.returnedWith') }}</span>
          {{ version.reviewComment }}
        </FormAlert>
        <p v-if="problemCount === 0" class="text-success">{{ t('pages.admin.builder.ready') }}</p>
        <p v-else class="text-muted">{{ t('pages.admin.builder.problemCount', { count: problemCount }) }}</p>
        <div>
          <BaseButton :disabled="problemCount > 0" :loading="busy" @click="act('submit')">
            {{ t('pages.admin.review.submit') }}
          </BaseButton>
        </div>
      </template>

      <template v-else-if="version.status === 'InReview'">
        <p class="text-muted">
          {{
            t('pages.admin.review.inReview', {
              date: version.submittedAt ? d(new Date(version.submittedAt), 'long') : '',
            })
          }}
        </p>
        <div class="flex flex-wrap gap-2">
          <BaseButton :loading="busy" @click="act('publish')">{{
            t('pages.admin.review.publish')
          }}</BaseButton>
          <BaseButton variant="secondary" @click="returning = true">{{
            t('pages.admin.review.sendBack')
          }}</BaseButton>
        </div>
      </template>

      <template v-else-if="version.status === 'Published'">
        <p class="text-muted">
          {{
            t('pages.admin.review.published', {
              date: version.publishedAt ? d(new Date(version.publishedAt), 'long') : '',
            })
          }}
        </p>
        <div>
          <BaseButton variant="secondary" @click="retiring = true">{{
            t('pages.admin.review.retire')
          }}</BaseButton>
        </div>
      </template>

      <p v-else class="text-muted">{{ t('pages.admin.review.retired') }}</p>
    </section>

    <BaseDialog v-model:open="returning" :title="t('pages.admin.review.sendBack')">
      <form id="return-form" class="flex flex-col gap-3" novalidate @submit.prevent="sendBack">
        <FormAlert v-if="error">{{ error }}</FormAlert>
        <BaseTextarea
          id="return-comment"
          v-model="comment"
          :label="t('pages.admin.review.comment')"
          :hint="t('pages.admin.review.commentHint')"
          :maxlength="2000"
          required
        />
      </form>
      <template #footer>
        <BaseButton variant="secondary" @click="returning = false">{{ t('common.cancel') }}</BaseButton>
        <BaseButton type="submit" form="return-form" :loading="busy" :disabled="!comment.trim()">
          {{ t('pages.admin.review.sendBack') }}
        </BaseButton>
      </template>
    </BaseDialog>

    <BaseDialog v-model:open="retiring" :title="t('pages.admin.review.retire')">
      <p>{{ t('pages.admin.review.retireConfirm') }}</p>
      <template #footer>
        <BaseButton variant="secondary" @click="retiring = false">{{ t('common.cancel') }}</BaseButton>
        <BaseButton variant="danger" :loading="busy" @click="retire">{{
          t('pages.admin.review.retire')
        }}</BaseButton>
      </template>
    </BaseDialog>
  </BaseCard>
</template>
