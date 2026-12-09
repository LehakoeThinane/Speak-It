<script setup lang="ts">
/**
 * Uploads a lesson video straight to the video host (TUS, resumable, in chunks) with a progress bar, then follows
 * its encoding status until it is ready. The new video's ID goes into the item form; saving the item keeps it.
 */
import { useQueryClient } from '@tanstack/vue-query'
import { computed, onBeforeUnmount, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import type { Upload } from 'tus-js-client'

import { createVideo, isProcessing, mediaKeys, startUpload, useVideo } from '@/api/media'
import FormAlert from '@/components/FormAlert.vue'
import BaseBadge from '@/components/ui/BaseBadge.vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import ProgressBar from '@/components/ui/ProgressBar.vue'

const props = withDefaults(defineProps<{ id: string; title: string; disabled?: boolean }>(), {
  disabled: false,
})
const mediaId = defineModel<string>({ required: true })

const { t } = useI18n()
const queryClient = useQueryClient()
const video = useVideo(() => mediaId.value || null)

const upload = ref<Upload | null>(null)
const sent = ref(0)
const total = ref(0)
const error = ref<string | null>(null)
const uploading = computed(() => upload.value !== null)
const percent = computed(() => (total.value ? Math.round((sent.value / total.value) * 100) : 0))

const status = computed(() => video.data.value?.status)
const tones: Record<string, 'info' | 'success' | 'danger'> = {
  Uploading: 'info',
  Encoding: 'info',
  Ready: 'success',
  Failed: 'danger',
}

async function onFile(event: Event): Promise<void> {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0]
  input.value = ''
  if (!file) return

  error.value = null
  sent.value = 0
  total.value = file.size
  try {
    const created = await createVideo(props.title.trim() || file.name)
    queryClient.setQueryData(mediaKeys.video(created.video.id), created.video)
    upload.value = await startUpload(file, created.upload, {
      onProgress: (bytes, of) => {
        sent.value = bytes
        total.value = of
      },
      onSuccess: () => {
        upload.value = null
        mediaId.value = created.video.id
        void queryClient.invalidateQueries({ queryKey: mediaKeys.video(created.video.id) })
      },
      onError: () => {
        upload.value = null
        error.value = t('pages.admin.upload.failed')
      },
    })
  } catch {
    upload.value = null
    error.value = t('pages.admin.upload.failed')
  }
}

async function cancel(): Promise<void> {
  await upload.value?.abort(true)
  upload.value = null
}

onBeforeUnmount(() => void upload.value?.abort())
</script>

<template>
  <div class="flex flex-col gap-3">
    <span class="font-semibold text-text">{{ t('pages.admin.upload.label') }}</span>

    <FormAlert v-if="error">{{ error }}</FormAlert>

    <p v-if="mediaId && status" class="flex flex-wrap items-center gap-2" role="status">
      <BaseBadge :tone="tones[status] ?? 'neutral'">{{ t(`pages.admin.upload.status.${status}`) }}</BaseBadge>
      <span class="text-sm text-muted">{{
        isProcessing(status) ? t('pages.admin.upload.processingHint') : (video.data.value?.title ?? '')
      }}</span>
    </p>
    <p v-else-if="!mediaId && !uploading" class="text-sm text-muted">{{ t('pages.admin.upload.none') }}</p>

    <template v-if="uploading">
      <ProgressBar :value="percent" :max="100" :label="t('pages.admin.upload.progress')" show-value />
      <div>
        <BaseButton variant="secondary" @click="cancel">{{ t('pages.admin.upload.cancel') }}</BaseButton>
      </div>
    </template>

    <div v-else-if="!disabled">
      <label
        :for="id"
        class="inline-flex min-h-11 cursor-pointer items-center rounded-md border border-border bg-surface px-4 font-semibold text-text hover:bg-surface-muted has-focus-visible:outline-3 has-focus-visible:outline-focus"
      >
        {{ mediaId ? t('pages.admin.upload.replace') : t('pages.admin.upload.choose') }}
        <input :id="id" type="file" accept="video/*" class="sr-only" @change="onFile" />
      </label>
    </div>
  </div>
</template>
