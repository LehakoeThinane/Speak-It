import { describe, expect, it } from 'vitest'

import { daysLeft } from '@/api/learning'
import { nextLesson } from '@/pages/learn/learner'

const DAY = 86_400_000
const now = new Date('2026-12-10T10:00:00Z')
const at = (ms: number) => new Date(now.getTime() + ms).toISOString()

describe('daysLeft', () => {
  it('is 0 with no end date or once the end has passed', () => {
    expect(daysLeft(null, now)).toBe(0)
    expect(daysLeft(undefined, now)).toBe(0)
    expect(daysLeft(at(0), now)).toBe(0)
    expect(daysLeft(at(-DAY), now)).toBe(0)
  })

  it('says 14 for a trial that has just started', () => {
    expect(daysLeft(at(14 * DAY), now)).toBe(14)
  })

  it('still says 14 when the device clock is a little behind the server', () => {
    // The trial started on the server 30 seconds "ago" by its clock, which the device sees as the future.
    expect(daysLeft(at(14 * DAY + 30_000), now)).toBe(14)
    expect(daysLeft(at(14 * DAY + 59 * 60_000), now)).toBe(14)
  })

  it('rounds partial days up, so the last day says 1', () => {
    expect(daysLeft(at(13 * DAY + 5 * 3_600_000), now)).toBe(14)
    expect(daysLeft(at(3 * 3_600_000), now)).toBe(1)
    expect(daysLeft(at(60_000), now)).toBe(1)
  })
})

describe('nextLesson', () => {
  const modules = [
    {
      items: [
        { id: 'a', access: 'Open' },
        { id: 'b', access: 'Open' },
      ],
    },
    { items: [{ id: 'c', access: 'Locked' }] },
  ]

  it('is the first open lesson not yet done, across modules', () => {
    expect(nextLesson(modules, () => false)?.id).toBe('a')
    expect(nextLesson(modules, (id) => id === 'a')?.id).toBe('b')
  })

  it('skips locked lessons and is null when every open one is done', () => {
    expect(nextLesson(modules, (id) => id !== 'c')).toBeNull()
    expect(nextLesson([], () => false)).toBeNull()
  })
})

describe('dashboard tips', () => {
  it('has exactly as many tips as the dashboard rotates through (TIP_COUNT)', async () => {
    const en = (await import('@/locales/en.json')).default as { pages: { dashboard: { tips: string[] } } }
    expect(en.pages.dashboard.tips).toHaveLength(5)
  })
})
