<script setup lang="ts">
/** One course: edit its details, see its versions, and start a new version from the published one. */
import { useQueryClient } from '@tanstack/vue-query'
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink, useRouter } from 'vue-router'

import { api } from '@/api'
import { catalogueKeys, ifMatch, useCourse } from '@/api/catalogue'
import { readProblem } from '@/api/problems'
import FormAlert from '@/components/FormAlert.vue'
import BaseBreadcrumbs from '@/components/ui/BaseBreadcrumbs.vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import BaseCard from '@/components/ui/BaseCard.vue'
import ErrorState from '@/components/ui/ErrorState.vue'
import SkeletonBlock from '@/components/ui/SkeletonBlock.vue'
import { useToast } from '@/composables/useToast'

import CourseForm from './CourseForm.vue'
import type { CourseFormValues } from './slug'
import VersionStatusBadge from './VersionStatusBadge.vue'

const props = defineProps<{ courseId: string }>()

const { t, d } = useI18n()
const router = useRouter()
const toast = useToast()
const queryClient = useQueryClient()
const course = useCourse(() => props.courseId)
const starting = ref(false)
const startError = ref<string | null>(null)

const initial = computed<CourseFormValues | undefined>(() => {
  const c = course.data.value
  return c
    ? { trackId: c.trackId, level: c.level, slug: c.slug, title: c.title, summary: c.summary }
    : undefined
})
const hasOpenVersion = computed(() =>
  (course.data.value?.versions ?? []).some((v) => v.status === 'Draft' || v.status === 'InReview'),
)
const hasPublished = computed(() => (course.data.value?.versions ?? []).some((v) => v.status === 'Published'))

/** Saves with the course's ETag; if another admin saved first, reloads theirs so the form shows it. */
async function save(values: CourseFormValues) {
  const current = course.data.value
  const result = await api.client.PUT('/api/v1/catalogue/courses/{courseId}', {
    params: { path: { courseId: props.courseId } },
    body: {
      trackId: values.trackId,
      level: values.level,
      title: values.title,
      summary: values.summary || null,
    },
    headers: current ? ifMatch(current) : {},
  })
  if (result.response.status === 409) {
    await queryClient.invalidateQueries({ queryKey: catalogueKeys.course(props.courseId) })
  }
  if (result.data) {
    queryClient.setQueryData(catalogueKeys.course(props.courseId), result.data)
    void queryClient.invalidateQueries({ queryKey: catalogueKeys.courses })
    toast.show(t('pages.admin.course.saved'))
  }
  return result
}

async function startNewVersion(): Promise<void> {
  starting.value = true
  startError.value = null
  const { data, error, response } = await api.client.POST('/api/v1/catalogue/courses/{courseId}/versions', {
    params: { path: { courseId: props.courseId } },
  })
  starting.value = false
  if (data) {
    queryClient.setQueryData(catalogueKeys.version(data.id), data)
    await queryClient.invalidateQueries({ queryKey: catalogueKeys.course(props.courseId) })
    await router.push({ name: 'admin-builder', params: { versionId: data.id } })
  } else {
    const code = readProblem(error, response).code
    startError.value = t(`errors.${code}`, t('errors.generic'))
  }
}
</script>

<template>
  <div class="flex flex-col gap-6">
    <BaseBreadcrumbs
      :items="[
        { label: $t('pages.admin.courses.title'), to: { name: 'admin-courses' } },
        { label: course.data.value?.title ?? $t('common.loading') },
      ]"
    />

    <ErrorState v-if="course.isError.value" @retry="course.refetch()" />
    <SkeletonBlock v-else-if="!course.data.value" class="h-64" />

    <template v-else>
      <h1 class="text-2xl font-semibold text-text">{{ course.data.value.title }}</h1>

      <div class="grid gap-6 md:grid-cols-2">
        <BaseCard>
          <h2 class="mb-4 text-lg font-semibold">{{ $t('pages.admin.course.details') }}</h2>
          <p class="mb-4 text-sm text-muted">
            {{ $t('pages.admin.course.slugFixed', { slug: course.data.value.slug }) }}
          </p>
          <CourseForm :initial="initial" :submit-label="$t('pages.admin.course.save')" :save="save" />
        </BaseCard>

        <BaseCard>
          <h2 class="mb-4 text-lg font-semibold">{{ $t('pages.admin.course.versions') }}</h2>
          <ul class="flex flex-col gap-2">
            <li
              v-for="version in course.data.value.versions"
              :key="version.id"
              class="flex flex-wrap items-center justify-between gap-2 rounded border border-border p-3"
            >
              <RouterLink
                :to="{ name: 'admin-builder', params: { versionId: version.id } }"
                class="inline-flex min-h-11 items-center gap-2 font-medium text-primary underline-offset-2 hover:underline"
              >
                {{ $t('pages.admin.versionNumber', { number: version.number }) }}
                <VersionStatusBadge :status="version.status" />
              </RouterLink>
              <span class="text-sm text-muted">
                {{
                  version.publishedAt
                    ? $t('pages.admin.course.publishedOn', {
                        date: d(new Date(version.publishedAt), 'short'),
                      })
                    : $t('pages.admin.course.updatedOn', { date: d(new Date(version.updatedAt), 'short') })
                }}
              </span>
            </li>
          </ul>

          <div class="mt-4 flex flex-col gap-2">
            <FormAlert v-if="startError">{{ startError }}</FormAlert>
            <BaseButton
              variant="secondary"
              :disabled="hasOpenVersion || !hasPublished"
              :loading="starting"
              @click="startNewVersion"
            >
              {{ $t('pages.admin.course.newVersion') }}
            </BaseButton>
            <p class="text-sm text-muted">
              {{
                hasOpenVersion
                  ? $t('pages.admin.course.newVersionBlockedOpen')
                  : !hasPublished
                    ? $t('pages.admin.course.newVersionBlockedUnpublished')
                    : $t('pages.admin.course.newVersionHint')
              }}
            </p>
          </div>
        </BaseCard>
      </div>
    </template>
  </div>
</template>
