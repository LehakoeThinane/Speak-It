<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { RouterLink } from 'vue-router'

import type { PublishedCourse } from '@/api/learning'
import BaseBadge from '@/components/ui/BaseBadge.vue'

import { studyTime, trackFill } from './learner'

defineProps<{ course: PublishedCourse }>()

const { t } = useI18n()
</script>

<template>
  <article
    class="group relative flex h-full flex-col overflow-hidden rounded-lg border border-border bg-surface shadow-card transition-shadow focus-within:ring-2 focus-within:ring-primary hover:shadow-lg dark:shadow-none"
  >
    <div :class="['h-2', trackFill(course.trackCode)]" aria-hidden="true" />
    <div class="flex flex-1 flex-col gap-3 p-5">
      <p class="flex flex-wrap items-center gap-2 text-sm">
        <BaseBadge tone="primary">{{ t('pages.catalogue.level', { level: course.level }) }}</BaseBadge>
        <span class="text-muted">{{ t(`pages.admin.tracks.${course.trackCode}`, course.trackCode) }}</span>
      </p>
      <h3 class="text-lg font-semibold text-text">
        <!-- The whole card is clickable through this link's ::after; the link stays the one tab stop. -->
        <RouterLink
          :to="{ name: 'course', params: { courseId: course.id } }"
          class="after:absolute after:inset-0 focus:outline-none"
        >
          {{ course.title }}
        </RouterLink>
      </h3>
      <p class="line-clamp-3 text-muted">{{ course.summary }}</p>
      <p class="mt-auto flex flex-wrap gap-x-3 gap-y-1 pt-2 text-sm text-muted">
        <span>{{ t('pages.catalogue.weeks', Number(course.weeks)) }}</span>
        <span aria-hidden="true">·</span>
        <span>{{ t('pages.catalogue.lessons', Number(course.itemCount)) }}</span>
        <span aria-hidden="true">·</span>
        <span>{{ studyTime(t, Number(course.totalMinutes)) }}</span>
      </p>
    </div>
  </article>
</template>

