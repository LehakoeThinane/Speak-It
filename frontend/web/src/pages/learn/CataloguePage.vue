<script setup lang="ts">
/**
 * The course catalogue for signed-in users (Stage 3 D10): published courses, filterable by track and level, with a
 * search over titles and summaries. Filtering is client-side: the catalogue is small and already loaded.
 */
import { computed, ref, useId } from 'vue'
import { useI18n } from 'vue-i18n'

import { usePublishedCourses } from '@/api/learning'
import BaseButton from '@/components/ui/BaseButton.vue'
import BaseTabs, { type TabItem } from '@/components/ui/BaseTabs.vue'
import { controlClass } from '@/components/ui/fieldStyles'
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

const search = ref('')
const level = ref<string | null>(null)
const searchId = useId()

/** CEFR levels on offer, in order (A1 before B2). */
const levels = computed(() => [...new Set((query.data.value ?? []).map((c) => c.level))].sort())

const courses = computed(() => {
  const words = search.value.trim().toLocaleLowerCase().split(/\s+/).filter(Boolean)
  return (query.data.value ?? []).filter((c) => {
    if (track.value !== 'all' && c.trackCode !== track.value) return false
    if (level.value && c.level !== level.value) return false
    const text = `${c.title} ${c.summary}`.toLocaleLowerCase()
    return words.every((w) => text.includes(w))
  })
})

const filtered = computed(() => search.value.trim() !== '' || level.value !== null || track.value !== 'all')

function clearFilters(): void {
  search.value = ''
  level.value = null
  track.value = 'all'
}
</script>

<template>
  <div class="flex flex-col gap-6">
    <header class="flex flex-col gap-2">
      <h1 class="text-3xl font-semibold text-text">{{ t('pages.catalogue.heading') }}</h1>
      <p class="max-w-2xl text-lg text-muted">{{ t('pages.catalogue.intro') }}</p>
    </header>

    <ErrorState v-if="query.isError.value" @retry="query.refetch()" />

    <div v-else-if="!query.data.value" class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3 2xl:grid-cols-4">
      <SkeletonBlock v-for="n in 3" :key="n" class="h-56" />
    </div>

    <EmptyState
      v-else-if="query.data.value.length === 0"
      :title="t('pages.catalogue.emptyTitle')"
      :body="t('pages.catalogue.emptyBody')"
    />

    <template v-else>
      <div class="glass flex flex-col gap-4 rounded-2xl p-4 sm:flex-row sm:items-end">
        <div class="flex flex-1 flex-col gap-1.5">
          <label :for="searchId" class="font-medium text-text">{{ t('pages.catalogue.search') }}</label>
          <div class="relative">
            <svg
              viewBox="0 0 20 20"
              fill="currentColor"
              class="pointer-events-none absolute start-3 top-1/2 size-5 -translate-y-1/2 text-muted"
              aria-hidden="true"
            >
              <path
                fill-rule="evenodd"
                d="M9 3.5a5.5 5.5 0 1 0 0 11 5.5 5.5 0 0 0 0-11ZM2 9a7 7 0 1 1 12.45 4.39l3.08 3.08a.75.75 0 1 1-1.06 1.06l-3.08-3.08A7 7 0 0 1 2 9Z"
                clip-rule="evenodd"
              />
            </svg>
            <input
              :id="searchId"
              v-model="search"
              type="search"
              :class="[...controlClass(false), 'ps-10']"
              :placeholder="t('pages.catalogue.searchPlaceholder')"
            />
          </div>
        </div>
        <fieldset v-if="levels.length > 1" class="flex flex-col gap-1.5">
          <legend class="mb-1.5 font-medium text-text">{{ t('pages.catalogue.levelFilter') }}</legend>
          <div class="flex flex-wrap gap-2">
            <button
              v-for="code in [null, ...levels]"
              :key="code ?? 'any'"
              type="button"
              :aria-pressed="level === code"
              class="min-h-11 min-w-11 rounded-full border border-border px-4 font-semibold text-muted transition-all hover:border-primary hover:text-primary aria-pressed:border-primary aria-pressed:bg-primary aria-pressed:text-on-primary aria-pressed:shadow-glow-primary"
              @click="level = code"
            >
              {{ code ?? t('pages.catalogue.anyLevel') }}
            </button>
          </div>
        </fieldset>
      </div>

      <BaseTabs id="track-filter" v-model="track" :label="t('pages.catalogue.filter')" :tabs="tabs">
        <p class="sr-only" role="status">{{ t('pages.catalogue.resultCount', courses.length) }}</p>
        <ul
          v-if="courses.length > 0"
          class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3 2xl:grid-cols-4"
          :aria-label="t('pages.catalogue.listLabel')"
        >
          <li v-for="course in courses" :key="course.id">
            <CourseCard :course="course" />
          </li>
        </ul>
        <div v-else class="glass flex flex-col items-center gap-3 rounded-2xl px-6 py-12 text-center">
          <p class="text-lg font-semibold">{{ t('pages.catalogue.noMatchTitle') }}</p>
          <p class="text-muted">{{ t('pages.catalogue.noMatchBody') }}</p>
          <BaseButton v-if="filtered" variant="secondary" @click="clearFilters">
            {{ t('pages.catalogue.clearFilters') }}
          </BaseButton>
        </div>
      </BaseTabs>
    </template>
  </div>
</template>
