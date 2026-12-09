<script setup lang="ts">
/** A lesson video's place in the learner preview: its status until learner playback arrives in Stage 3. */
import { useI18n } from 'vue-i18n'

import { useVideo } from '@/api/media'
import BaseBadge from '@/components/ui/BaseBadge.vue'

const props = defineProps<{ mediaId: string | null }>()

const { t } = useI18n()
const video = useVideo(() => props.mediaId)
</script>

<template>
  <div class="grid aspect-video place-items-center rounded bg-surface-muted p-4 text-center">
    <p v-if="!mediaId" class="text-muted">{{ t('pages.admin.preview.noVideo') }}</p>
    <p v-else-if="video.data.value" class="flex flex-col items-center gap-2">
      <BaseBadge :tone="video.data.value.status === 'Ready' ? 'success' : 'info'">
        {{ t(`pages.admin.upload.status.${video.data.value.status}`) }}
      </BaseBadge>
      <span class="text-muted">{{ t('pages.admin.preview.playbackLater') }}</span>
    </p>
    <p v-else class="text-muted">{{ t('common.loading') }}</p>
  </div>
</template>
