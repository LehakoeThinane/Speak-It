<script setup lang="ts">
/** Admin course list: every course with the version being worked on and the live one, plus "New course". */
import { useQueryClient } from '@tanstack/vue-query'
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink, useRouter } from 'vue-router'

import { api } from '@/api'
import { catalogueKeys, useCourses, useTracks, type CourseListItem } from '@/api/catalogue'
import BaseButton from '@/components/ui/BaseButton.vue'
import BaseDialog from '@/components/ui/BaseDialog.vue'
import DataTable from '@/components/ui/DataTable.vue'
import type { Sort } from '@/components/ui/dataTable'
import EmptyState from '@/components/ui/EmptyState.vue'
import ErrorState from '@/components/ui/ErrorState.vue'

import CourseForm from './CourseForm.vue'
import type { CourseFormValues } from './slug'
import VersionStatusBadge from './VersionStatusBadge.vue'

const { t, d } = useI18n()
const router = useRouter()
const queryClient = useQueryClient()
const courses = useCourses()
const tracks = useTracks()
const creating = ref(false)
const sort = ref<Sort | null>({ key: 'title', direction: 'asc' })

const columns = computed(() => [
  { key: 'title', label: t('pages.admin.courses.columns.title'), sortable: true },
  { key: 'track', label: t('pages.admin.courses.columns.track'), sortable: true },
  { key: 'level', label: t('pages.admin.courses.columns.level'), sortable: true },
  { key: 'open', label: t('pages.admin.courses.columns.open') },
  { key: 'live', label: t('pages.admin.courses.columns.live') },
  { key: 'updatedAt', label: t('pages.admin.courses.columns.updated'), sortable: true },
])

const trackCodes = computed(() => new Map((tracks.data.value ?? []).map((tr) => [tr.id, tr.code])))

type Row = CourseListItem & { track: string } & Record<string, unknown>

const rows = computed<Row[]>(() => {
  const list: Row[] = (courses.data.value ?? []).map((c) => ({
    ...c,
    track: t(`pages.admin.tracks.${trackCodes.value.get(c.trackId) ?? 'unknown'}`),
  }))
  const s = sort.value
  if (!s) return list
  const factor = s.direction === 'asc' ? 1 : -1
  return [...list].sort((a, b) => String(a[s.key]).localeCompare(String(b[s.key])) * factor)
})

async function create(values: CourseFormValues) {
  const result = await api.client.POST('/api/v1/catalogue/courses', {
    body: { ...values, summary: values.summary || null },
  })
  if (result.data) {
    await queryClient.invalidateQueries({ queryKey: catalogueKeys.courses })
    creating.value = false
    await router.push({ name: 'admin-builder', params: { versionId: result.data.draftVersionId } })
  }
  return result
}
</script>

<template>
  <div class="flex flex-col gap-6">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <h1 class="text-2xl font-semibold text-text">{{ $t('pages.admin.courses.title') }}</h1>
      <BaseButton @click="creating = true">{{ $t('pages.admin.courses.new') }}</BaseButton>
    </div>

    <ErrorState v-if="courses.isError.value" @retry="courses.refetch()" />

    <EmptyState
      v-else-if="courses.data.value?.length === 0"
      :title="$t('pages.admin.courses.emptyTitle')"
      :body="$t('pages.admin.courses.emptyBody')"
    >
      <BaseButton @click="creating = true">{{ $t('pages.admin.courses.new') }}</BaseButton>
    </EmptyState>

    <DataTable
      v-else
      v-model:sort="sort"
      :caption="$t('pages.admin.courses.caption')"
      :columns="columns"
      :rows="rows"
      row-key="id"
      :loading="courses.isPending.value"
    >
      <template #cell-title="{ row }">
        <RouterLink
          :to="{ name: 'admin-course', params: { courseId: String(row.id) } }"
          class="font-medium text-primary underline-offset-2 hover:underline"
        >
          {{ row.title }}
        </RouterLink>
      </template>
      <template #cell-open="{ row }">
        <RouterLink
          v-if="row.openVersion"
          :to="{ name: 'admin-builder', params: { versionId: (row as Row).openVersion!.id } }"
          class="inline-flex min-h-11 items-center gap-2 text-primary underline-offset-2 hover:underline"
        >
          {{ $t('pages.admin.versionNumber', { number: (row as Row).openVersion!.number }) }}
          <VersionStatusBadge :status="(row as Row).openVersion!.status" />
        </RouterLink>
        <span v-else class="text-muted">{{ $t('pages.admin.none') }}</span>
      </template>
      <template #cell-live="{ row }">
        <span v-if="row.liveVersion">
          {{ $t('pages.admin.versionNumber', { number: (row as Row).liveVersion!.number }) }}
        </span>
        <span v-else class="text-muted">{{ $t('pages.admin.notPublished') }}</span>
      </template>
      <template #cell-updatedAt="{ row }">
        {{ d(new Date(String(row.updatedAt)), 'short') }}
      </template>
    </DataTable>

    <BaseDialog v-model:open="creating" :title="$t('pages.admin.courses.new')">
      <CourseForm v-if="creating" creating :submit-label="$t('pages.admin.courses.create')" :save="create" />
    </BaseDialog>
  </div>
</template>
