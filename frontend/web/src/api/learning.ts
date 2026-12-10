import { useQuery, type QueryClient } from '@tanstack/vue-query'
import { toValue, type MaybeRefOrGetter } from 'vue'

import { api } from '.'
import { readProblem, type Problem } from './problems'
import type { components } from './schema'

export type PublishedCourse = components['schemas']['PublishedCourseSummary']
export type PublishedCourseDetail = components['schemas']['PublishedCourseDetail']
export type Enrolment = components['schemas']['EnrolmentDto']
export type EnrolmentOutline = components['schemas']['EnrolmentOutline']
export type OutlineEntry = components['schemas']['OutlineEntry']
export type LessonContent = components['schemas']['LessonContent']

export const learningKeys = {
  courses: ['learning', 'courses'] as const,
  course: (id: string) => ['learning', 'course', id] as const,
  enrolments: ['learning', 'enrolments'] as const,
  outline: (id: string) => ['learning', 'outline', id] as const,
  item: (enrolmentId: string, itemId: string) => ['learning', 'item', enrolmentId, itemId] as const,
}

function unwrap<T>(data: T | undefined, response: Response): T {
  if (data === undefined) throw new Error(`HTTP ${response.status}`)
  return data
}

/** Published courses (signed-in users only). */
export function usePublishedCourses() {
  return useQuery({
    queryKey: learningKeys.courses,
    queryFn: async () => {
      const { data, response } = await api.client.GET('/api/v1/courses')
      return unwrap(data, response)
    },
  })
}

export function usePublishedCourse(courseId: MaybeRefOrGetter<string>) {
  return useQuery({
    queryKey: () => learningKeys.course(toValue(courseId)),
    queryFn: async () => {
      const { data, response } = await api.client.GET('/api/v1/courses/{courseId}', {
        params: { path: { courseId: toValue(courseId) } },
      })
      return unwrap(data, response)
    },
    retry: false,
  })
}

/** The caller's enrolments: a guardian gets each child's, a learner their own. */
export function useEnrolments() {
  return useQuery({
    queryKey: learningKeys.enrolments,
    queryFn: async () => {
      const { data, response } = await api.client.GET('/api/v1/enrolments')
      return unwrap(data, response)
    },
  })
}

export function useEnrolmentOutline(enrolmentId: MaybeRefOrGetter<string>) {
  return useQuery({
    queryKey: () => learningKeys.outline(toValue(enrolmentId)),
    queryFn: async () => {
      const { data, response } = await api.client.GET('/api/v1/enrolments/{enrolmentId}/outline', {
        params: { path: { enrolmentId: toValue(enrolmentId) } },
      })
      return unwrap(data, response)
    },
    retry: false,
  })
}

/** One lesson's content. Locked lessons answer 403, which the page shows as "not open yet". */
export function useLessonItem(enrolmentId: MaybeRefOrGetter<string>, itemId: MaybeRefOrGetter<string | null>) {
  return useQuery({
    queryKey: () => learningKeys.item(toValue(enrolmentId), toValue(itemId) ?? ''),
    enabled: () => toValue(itemId) !== null,
    queryFn: async () => {
      const { data, error, response } = await api.client.GET('/api/v1/enrolments/{enrolmentId}/items/{itemId}', {
        params: { path: { enrolmentId: toValue(enrolmentId), itemId: toValue(itemId) ?? '' } },
      })
      if (!data) throw new ProblemError(readProblem(error, response))
      return data
    },
    retry: false,
  })
}

/** A failed request as an Error, so query error states keep the API's problem code. */
export class ProblemError extends Error {
  constructor(readonly problem: Problem) {
    super(problem.code)
    this.name = 'ProblemError'
  }
}

export type StartTrialResult = { ok: true; enrolment: Enrolment } | { ok: false; problem: Problem }

/** Starts the account's one free trial. Only the account holder may (the server checks). */
export async function startTrial(
  queryClient: QueryClient,
  body: { learnerId: string; courseId: string },
): Promise<StartTrialResult> {
  try {
    const { data, error, response } = await api.client.POST('/api/v1/enrolments/trials', { body })
    if (data) {
      await queryClient.invalidateQueries({ queryKey: learningKeys.enrolments })
      return { ok: true, enrolment: data }
    }
    return { ok: false, problem: readProblem(error, response) }
  } catch {
    return { ok: false, problem: { status: 0, code: 'network', fields: {} } }
  }
}

/** Whole days left before a moment, rounded up (0 once it has passed). */
const DAY_MS = 86_400_000
/** How far the device clock may be behind the server before the count rounds up a day. */
const CLOCK_SKEW_MS = 3_600_000

/**
 * Whole days of access left, rounded up, so the last day still says "1 day left". A device clock that runs a little
 * behind the server must not turn a fresh 14-day trial into "15 days left", so up to an hour of skew is absorbed.
 */
export function daysLeft(until: string | null | undefined, now: Date = new Date()): number {
  if (!until) return 0
  const ms = new Date(until).getTime() - now.getTime()
  if (ms <= 0) return 0
  return Math.max(1, Math.ceil((ms - CLOCK_SKEW_MS) / DAY_MS))
}
