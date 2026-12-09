import { QueryClient } from '@tanstack/vue-query'
import { mount } from '@vue/test-utils'
import { describe, expect, it, vi } from 'vitest'
import { createI18n } from 'vue-i18n'

import { catalogueKeys, changeVersion, ifMatch, type CourseVersion, type UnlockRule } from '@/api/catalogue'
import UnlockRulePicker from '@/pages/admin/UnlockRulePicker.vue'
import { itemStep, moveTo, shift } from '@/pages/admin/order'
import { slugify } from '@/pages/admin/slug'

describe('reordering helpers', () => {
  it('moves an entry to a new place without changing the input', () => {
    const ids = ['a', 'b', 'c', 'd']
    expect(moveTo(ids, 0, 2)).toEqual(['b', 'c', 'a', 'd'])
    expect(moveTo(ids, 3, 0)).toEqual(['d', 'a', 'b', 'c'])
    expect(moveTo(ids, 1, 99)).toEqual(['a', 'c', 'd', 'b'])
    expect(moveTo(ids, 9, 0)).toEqual(ids)
    expect(ids).toEqual(['a', 'b', 'c', 'd'])
  })

  it('shifts one place and stays put at the edges', () => {
    expect(shift(['a', 'b', 'c'], 1, -1)).toEqual(['b', 'a', 'c'])
    expect(shift(['a', 'b', 'c'], 1, 1)).toEqual(['a', 'c', 'b'])
    expect(shift(['a', 'b', 'c'], 0, -1)).toEqual(['a', 'b', 'c'])
    expect(shift(['a', 'b', 'c'], 2, 1)).toEqual(['a', 'b', 'c'])
  })

  it('swaps items inside a module', () => {
    expect(itemStep([3, 2], { moduleIndex: 0, itemIndex: 1 }, 1)).toEqual({
      kind: 'reorder',
      order: [0, 2, 1],
    })
  })

  it('carries items across module boundaries so buttons reach every place a drag can', () => {
    expect(itemStep([3, 2], { moduleIndex: 1, itemIndex: 0 }, -1)).toEqual({
      kind: 'move',
      toModuleIndex: 0,
      index: 3,
    })
    expect(itemStep([3, 2], { moduleIndex: 0, itemIndex: 2 }, 1)).toEqual({
      kind: 'move',
      toModuleIndex: 1,
      index: 0,
    })
    expect(itemStep([3, 0], { moduleIndex: 0, itemIndex: 2 }, 1)).toEqual({
      kind: 'move',
      toModuleIndex: 1,
      index: 0,
    })
  })

  it('does nothing at the very start or end of the course', () => {
    expect(itemStep([3, 2], { moduleIndex: 0, itemIndex: 0 }, -1)).toEqual({ kind: 'none' })
    expect(itemStep([3, 2], { moduleIndex: 1, itemIndex: 1 }, 1)).toEqual({ kind: 'none' })
  })
})

describe('slugify', () => {
  it('follows the server slug rule', () => {
    expect(slugify('Everyday English: Part 1')).toBe('everyday-english-part-1')
    expect(slugify('  Café   Talk!! ')).toBe('cafe-talk')
    expect(slugify('---')).toBe('')
    expect(slugify('a'.repeat(99) + ' b')).toBe('a'.repeat(99))
  })
})

function version(rowVersion = 7): CourseVersion {
  return {
    id: 'v1',
    courseId: 'c1',
    number: 1,
    status: 'Draft',
    rowVersion,
    createdByUserId: 'u1',
    createdAt: '2026-12-01T00:00:00Z',
    updatedAt: '2026-12-01T00:00:00Z',
    submittedByUserId: null,
    submittedAt: null,
    reviewedByUserId: null,
    reviewedAt: null,
    reviewComment: null,
    publishedAt: null,
    retiredAt: null,
    modules: [],
    problems: {},
  }
}

describe('changeVersion', () => {
  it('sends the row version as a quoted ETag', () => {
    expect(ifMatch({ rowVersion: 42 })).toEqual({ 'If-Match': '"42"' })
  })

  it('puts the version the server returns into the cache', async () => {
    const client = new QueryClient()
    const call = vi
      .fn()
      .mockResolvedValue({ data: version(8), response: new Response(null, { status: 200 }) })

    const result = await changeVersion(client, version(7), call)

    expect(call).toHaveBeenCalledWith({ 'If-Match': '"7"' })
    expect(result).toEqual({ ok: true, version: version(8) })
    expect(client.getQueryData(catalogueKeys.version('v1'))).toEqual(version(8))
  })

  it('reloads the version when someone else saved first', async () => {
    const client = new QueryClient()
    client.setQueryData(catalogueKeys.version('v1'), version(7))
    const invalidate = vi.spyOn(client, 'invalidateQueries')
    const call = vi.fn().mockResolvedValue({
      error: { code: 'catalogue.version_changed' },
      response: new Response(null, { status: 409 }),
    })

    const result = await changeVersion(client, version(7), call)

    expect(result).toEqual({
      ok: false,
      problem: { status: 409, code: 'catalogue.version_changed', fields: {} },
    })
    expect(invalidate).toHaveBeenCalledWith({ queryKey: catalogueKeys.version('v1') })
  })

  it('reports field errors without touching the cache', async () => {
    const client = new QueryClient()
    client.setQueryData(catalogueKeys.version('v1'), version(7))
    const call = vi.fn().mockResolvedValue({
      error: { code: 'validation.failed', errors: { title: ['catalogue.title_required'] } },
      response: new Response(null, { status: 400 }),
    })

    const result = await changeVersion(client, version(7), call)

    expect(result).toEqual({
      ok: false,
      problem: { status: 400, code: 'validation.failed', fields: { title: ['catalogue.title_required'] } },
    })
    expect(client.getQueryData(catalogueKeys.version('v1'))).toEqual(version(7))
  })

  it('turns a network failure into a problem', async () => {
    const result = await changeVersion(
      new QueryClient(),
      version(),
      vi.fn().mockRejectedValue(new TypeError('offline')),
    )
    expect(result).toEqual({ ok: false, problem: { status: 0, code: 'network', fields: {} } })
  })
})

describe('UnlockRulePicker', () => {
  const i18n = createI18n({ legacy: false, locale: 'en', missingWarn: false, fallbackWarn: false })

  function mountPicker(rule: UnlockRule) {
    return mount(UnlockRulePicker, {
      props: {
        id: 'unlock',
        modelValue: rule,
        'onUpdate:modelValue': (value: UnlockRule) => wrapper.setProps({ modelValue: value }),
      },
      global: { plugins: [i18n] },
    })
  }
  let wrapper: ReturnType<typeof mountPicker>

  it('asks for days only for the "after days" rule, defaulting to a week', async () => {
    wrapper = mountPicker({ kind: 'Always', days: null })
    expect(wrapper.find('#unlock-days').exists()).toBe(false)

    await wrapper.get('#unlock-AfterDays').setValue(true)

    expect(wrapper.props('modelValue')).toEqual({ kind: 'AfterDays', days: 7 })
    expect((wrapper.get('#unlock-days').element as HTMLInputElement).value).toBe('7')
  })

  it('clears the days when switching back', async () => {
    wrapper = mountPicker({ kind: 'AfterDays', days: 14 })
    await wrapper.get('#unlock-days').setValue('30')
    expect(wrapper.props('modelValue')).toEqual({ kind: 'AfterDays', days: 30 })

    await wrapper.get('#unlock-AfterPrevious').setValue(true)

    expect(wrapper.props('modelValue')).toEqual({ kind: 'AfterPrevious', days: null })
    expect(wrapper.find('#unlock-days').exists()).toBe(false)
  })
})
