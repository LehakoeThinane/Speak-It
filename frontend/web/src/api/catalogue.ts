import { useQuery, useQueryClient, type QueryClient } from '@tanstack/vue-query'
import { toValue, type MaybeRefOrGetter } from 'vue'

import { api } from '.'
import { readProblem, type Problem } from './problems'
import type { components } from './schema'

export type Track = components['schemas']['TrackDto']
export type CourseListItem = components['schemas']['CourseListItem']
export type CourseDetail = components['schemas']['CourseDetail']
export type CourseVersion = components['schemas']['CourseVersionDetail']
export type CourseModule = components['schemas']['CourseModuleDto']
export type LessonItem = components['schemas']['LessonItemDto']
export type UnlockRule = components['schemas']['UnlockRuleDto']
export type AddItemBody = components['schemas']['AddItemRequest']
export type UpdateItemBody = components['schemas']['UpdateItemRequest']

export const ITEM_TYPES = ['Video', 'Reading', 'Download', 'Quiz', 'Assignment', 'Speaking'] as const
export type ItemType = (typeof ITEM_TYPES)[number]
export const CEFR_LEVELS = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'] as const
export const UNLOCK_KINDS = ['Always', 'AfterPrevious', 'AfterDays'] as const
export type UnlockKind = (typeof UNLOCK_KINDS)[number]

/** Mirrors the server rules (LessonItem.CanBeGraded / HasMedia / HasBody), so the editor only shows what applies. */
export const canBeGraded = (type: string) => type === 'Quiz' || type === 'Assignment' || type === 'Speaking'
export const hasMedia = (type: string) => type === 'Video' || type === 'Download'
export const hasBody = (type: string) => type === 'Reading'

export const catalogueKeys = {
  tracks: ['catalogue', 'tracks'] as const,
  courses: ['catalogue', 'courses'] as const,
  course: (id: string) => ['catalogue', 'course', id] as const,
  version: (id: string) => ['catalogue', 'version', id] as const,
}

function unwrap<T>(data: T | undefined, response: Response): T {
  if (data === undefined) throw new Error(`HTTP ${response.status}`)
  return data
}

export function useTracks() {
  return useQuery({
    queryKey: catalogueKeys.tracks,
    queryFn: async () => {
      const { data, response } = await api.client.GET('/api/v1/catalogue/tracks')
      return unwrap(data, response)
    },
    staleTime: Infinity,
  })
}

export function useCourses() {
  return useQuery({
    queryKey: catalogueKeys.courses,
    queryFn: async () => {
      const { data, response } = await api.client.GET('/api/v1/catalogue/courses')
      return unwrap(data, response)
    },
  })
}

export function useCourse(courseId: MaybeRefOrGetter<string>) {
  return useQuery({
    queryKey: () => catalogueKeys.course(toValue(courseId)),
    queryFn: async () => {
      const { data, response } = await api.client.GET('/api/v1/catalogue/courses/{courseId}', {
        params: { path: { courseId: toValue(courseId) } },
      })
      return unwrap(data, response)
    },
  })
}

export function useVersion(versionId: MaybeRefOrGetter<string>) {
  return useQuery({
    queryKey: () => catalogueKeys.version(toValue(versionId)),
    queryFn: async () => {
      const { data, response } = await api.client.GET('/api/v1/catalogue/versions/{versionId}', {
        params: { path: { versionId: toValue(versionId) } },
      })
      return unwrap(data, response)
    },
  })
}

/** The If-Match header for a version: its row version as a quoted ETag (D9). */
export function ifMatch(version: Pick<CourseVersion, 'rowVersion'>): Record<string, string> {
  return { 'If-Match': `"${version.rowVersion}"` }
}

/** What a version change answers: the new version, or the problem. */
export type ChangeResult = { ok: true; version: CourseVersion } | { ok: false; problem: Problem }

type ChangeCall = (headers: Record<string, string>) => Promise<{
  data?: CourseVersion
  error?: unknown
  response: Response
}>

/**
 * Runs one change to a version with its current ETag, then puts the version the server sends back straight into
 * the cache, so the builder always shows (and next sends) the latest row version. If someone else saved first
 * (409 catalogue.version_changed) the cached version is reloaded so the admin sees their changes.
 */
export async function changeVersion(
  queryClient: QueryClient,
  version: CourseVersion,
  call: ChangeCall,
): Promise<ChangeResult> {
  let result: Awaited<ReturnType<ChangeCall>>
  try {
    result = await call(ifMatch(version))
  } catch {
    return { ok: false, problem: { status: 0, code: 'network', fields: {} } }
  }

  const { data, error, response } = result
  if (response.ok && data) {
    queryClient.setQueryData(catalogueKeys.version(version.id), data)
    void queryClient.invalidateQueries({ queryKey: catalogueKeys.courses })
    void queryClient.invalidateQueries({ queryKey: catalogueKeys.course(version.courseId) })
    return { ok: true, version: data }
  }

  const problem = readProblem(error, response)
  if (problem.code === 'catalogue.version_changed') {
    await queryClient.invalidateQueries({ queryKey: catalogueKeys.version(version.id) })
  }
  return { ok: false, problem }
}

/** For components: `change(call)` bound to the current version and query client. */
export function useVersionChange() {
  const queryClient = useQueryClient()
  return (version: CourseVersion, call: ChangeCall) => changeVersion(queryClient, version, call)
}
