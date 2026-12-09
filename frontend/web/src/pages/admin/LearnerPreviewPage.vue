<script setup lang="ts">
/**
 * The version as a learner will see it: weeks, lessons, how long each takes, when each opens and when it's
 * suggested to be done. Readings are rendered by the server's sanitising Markdown renderer (the same one used at
 * publish), and videos show their encoding status. Playback for learners comes with enrolment in Stage 3.
 */
import { computed, reactive } from 'vue'
import { useI18n } from 'vue-i18n'

import { api } from '@/api'
import { useCourse, useVersion, type LessonItem } from '@/api/catalogue'
import BaseBadge from '@/components/ui/BaseBadge.vue'
import BaseBreadcrumbs from '@/components/ui/BaseBreadcrumbs.vue'
import BaseCard from '@/components/ui/BaseCard.vue'
import ErrorState from '@/components/ui/ErrorState.vue'
import SkeletonBlock from '@/components/ui/SkeletonBlock.vue'

import PreviewVideo from './PreviewVideo.vue'
import VersionStatusBadge from './VersionStatusBadge.vue'

const props = defineProps<{ versionId: string }>()

const { t } = useI18n()
const query = useVersion(() => props.versionId)
const version = computed(() => query.data.value)
const course = useCourse(() => version.value?.courseId ?? '')

/** Rendered reading bodies by item ID, fetched when a reading is first opened. */
const bodies = reactive<Record<string, string>>({})

async function onToggle(event: Event, item: LessonItem): Promise<void> {
  if (!(event.target as HTMLDetailsElement).open || item.type !== 'Reading' || bodies[item.id] !== undefined)
    return
  if (item.bodyHtml) {
    bodies[item.id] = item.bodyHtml
    return
  }
  const { data } = await api.client.POST('/api/v1/catalogue/markdown-preview', {
    body: { markdown: item.bodyMarkdown ?? '' },
  })
  bodies[item.id] = data?.html ?? ''
}

function opens(item: LessonItem): string {
  if (item.isFreePreview) return t('pages.admin.preview.freePreview')
  switch (item.unlockRule.kind) {
    case 'AfterPrevious':
      return t('pages.admin.preview.opensAfterPrevious')
    case 'AfterDays':
      return t('pages.admin.preview.opensOnDay', { days: Number(item.unlockRule.days) })
    default:
      return t('pages.admin.preview.opensNow')
  }
}
</script>

<template>
  <div class="flex flex-col gap-6">
    <BaseBreadcrumbs
      :items="[
        { label: t('pages.admin.courses.title'), to: { name: 'admin-courses' } },
        {
          label: version ? t('pages.admin.versionNumber', { number: version.number }) : t('common.loading'),
          to: { name: 'admin-builder', params: { versionId } },
        },
        { label: t('pages.admin.preview.title') },
      ]"
    />

    <ErrorState v-if="query.isError.value" @retry="query.refetch()" />
    <SkeletonBlock v-else-if="!version" class="h-96" />

    <template v-else>
      <header class="flex flex-col gap-2">
        <p class="flex items-center gap-2 text-sm text-muted">
          {{ t('pages.admin.preview.banner') }}
          <VersionStatusBadge :status="version.status" />
        </p>
        <h1 class="text-2xl font-semibold text-text">{{ course.data.value?.title ?? '' }}</h1>
        <p v-if="course.data.value?.summary" class="text-muted">{{ course.data.value.summary }}</p>
      </header>

      <p v-if="version.modules.length === 0" class="text-muted">{{ t('pages.admin.preview.empty') }}</p>

      <BaseCard v-for="module in version.modules" :key="module.id">
        <h2 class="mb-3 text-lg font-semibold">
          {{ t('pages.admin.builder.moduleHeading', { week: module.week, title: module.title }) }}
        </h2>
        <ol class="flex flex-col gap-2">
          <li v-for="item in module.items" :key="item.id">
            <details class="rounded border border-border" @toggle="onToggle($event, item)">
              <summary class="flex min-h-11 cursor-pointer flex-wrap items-center gap-2 p-3">
                <BaseBadge>{{ t(`pages.admin.itemTypes.${item.type}`) }}</BaseBadge>
                <span class="me-auto font-medium">{{ item.title }}</span>
                <span class="text-sm text-muted">
                  {{ t('pages.admin.builder.minutes', { count: Number(item.estimatedMinutes) }) }} ·
                  {{ opens(item) }}
                  <template v-if="item.dueOffsetDays !== null">
                    · {{ t('pages.admin.preview.due', { days: Number(item.dueOffsetDays) }) }}
                  </template>
                </span>
              </summary>
              <div class="border-t border-border p-4">
                <PreviewVideo v-if="item.type === 'Video'" :media-id="item.mediaId" />
                <template v-else-if="item.type === 'Reading'">
                  <p v-if="bodies[item.id] === undefined" class="text-muted">{{ t('common.loading') }}</p>
                  <!-- Rendered by the server with raw HTML disabled and the output sanitised. -->
                  <!-- eslint-disable-next-line vue/no-v-html -->
                  <div v-else class="prose max-w-none" v-html="bodies[item.id]" />
                </template>
                <p v-else class="text-muted">{{ t('pages.admin.preview.comingLater') }}</p>
              </div>
            </details>
          </li>
        </ol>
      </BaseCard>
    </template>
  </div>
</template>
