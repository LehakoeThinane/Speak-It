<script setup lang="ts">
/** The course catalogue for signed-in users (Stage 3 D10): published courses, filterable by track. */
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'

import { usePublishedCourses } from '@/api/learning'
import BaseTabs, { type TabItem } from '@/components/ui/BaseTabs.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import ErrorState from '@/components/ui/ErrorState.vue'
import SkeletonBlock from '@/components/ui/SkeletonBlock.vue'

import CourseCard from './CourseCard.vue'

const { t } = useI18n()
const query = usePublishedCourses()
const track = ref('all')

const tabs = computed<TabItem<string>[]>(() => {
  const codes = [...new Set((query.data.value ?? []).map((c) => c.trackCode))]
  return [
    { value: 'all', label: t('pages.catalogue.allTracks') },
    ...codes.map((code) => ({ value: code, label: t(`pages.admin.tracks.${code}`, code) })),
  ]
})

const courses = computed(() =>
  (query.data.value ?? []).filter((c) => track.value === 'all' || c.trackCode === track.value),
)
</script>

<template>
  <div class="flex flex-col gap-6">
    <header class="flex flex-col gap-2">
      <h1 class="text-3xl font-semibold text-text">{{ t('pages.catalogue.heading') }}</h1>
      <p class="max-w-2xl text-lg text-muted">{{ t('pages.catalogue.intro') }}</p>
    </header>

    <ErrorState v-if="query.isError.value" @retry="query.refetch()" />

    <div v-else-if="!query.data.value" class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
      <SkeletonBlock v-for="n in 3" :key="n" class="h-56" />
    </div>

    <EmptyState
      v-else-if="query.data.value.length === 0"
      :title="t('pages.catalogue.emptyTitle')"
      :body="t('pages.catalogue.emptyBody')"
    />

    <BaseTabs v-else id="track-filter" v-model="track" :label="t('pages.catalogue.filter')" :tabs="tabs">
      <ul class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3" :aria-label="t('pages.catalogue.listLabel')">
        <li v-for="course in courses" :key="course.id">
          <CourseCard :course="course" />
        </li>
      </ul>
    </BaseTabs>
  </div>
</template>
