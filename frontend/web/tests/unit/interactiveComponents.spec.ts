import { mount } from '@vue/test-utils'
import { afterEach, beforeAll, describe, expect, it, vi } from 'vitest'
import { nextTick } from 'vue'
import { createI18n } from 'vue-i18n'

import BaseDialog from '@/components/ui/BaseDialog.vue'
import BasePagination from '@/components/ui/BasePagination.vue'
import { pageItems } from '@/components/ui/pagination'
import BaseTooltip from '@/components/ui/BaseTooltip.vue'
import DataTable from '@/components/ui/DataTable.vue'
import IconButton from '@/components/ui/IconButton.vue'
import { useToast } from '@/composables/useToast'

const i18n = createI18n({
  legacy: false,
  locale: 'en',
  missingWarn: false,
  fallbackWarn: false,
  messages: { en: { ui: { selectedCount: '{count} selected', page: 'Page {page}', noResults: 'None' } } },
})
const global = { plugins: [i18n] }

beforeAll(() => {
  // jsdom has no <dialog> behaviour; emulate the parts the component relies on.
  HTMLDialogElement.prototype.showModal = function (this: HTMLDialogElement) {
    this.setAttribute('open', '')
  }
  HTMLDialogElement.prototype.close = function (this: HTMLDialogElement) {
    this.removeAttribute('open')
    this.dispatchEvent(new Event('close'))
  }
})

describe('IconButton', () => {
  it('always has an accessible name', () => {
    const wrapper = mount(IconButton, { props: { label: 'Close' } })
    expect(wrapper.attributes('aria-label')).toBe('Close')
    expect(wrapper.classes()).toContain('size-11')
  })
})

describe('BaseDialog', () => {
  it('opens modally, is labelled by its title, and reports closing', async () => {
    const wrapper = mount(BaseDialog, {
      props: { title: 'Leave?', open: false, 'onUpdate:open': (v: boolean) => wrapper.setProps({ open: v }) },
      slots: { default: 'Body' },
      global,
      attachTo: document.body,
    })
    const dialog = wrapper.get('dialog')
    expect(dialog.attributes('open')).toBeUndefined()

    await wrapper.setProps({ open: true })
    await nextTick()
    expect(dialog.attributes('open')).toBeDefined()
    expect(wrapper.get(`#${dialog.attributes('aria-labelledby')}`).text()).toBe('Leave?')

    await wrapper.get('header button').trigger('click')
    expect(wrapper.props('open')).toBe(false)
    wrapper.unmount()
  })
})

describe('useToast', () => {
  afterEach(() => vi.useRealTimers())

  it('auto-dismisses success after 6 s but keeps errors until dismissed', () => {
    vi.useFakeTimers()
    const { toasts, show, dismiss } = useToast()
    show('Saved', 'success', 1000)
    const errorId = show('Failed', 'error')
    vi.advanceTimersByTime(5999)
    expect(toasts.value.map((t) => t.message)).toEqual(['Saved', 'Failed'])
    vi.advanceTimersByTime(1)
    expect(toasts.value.map((t) => t.message)).toEqual(['Failed'])
    dismiss(errorId)
    expect(toasts.value).toHaveLength(0)
  })
})

describe('BaseTooltip', () => {
  it('shows on focus, hides on Escape, and links by id', async () => {
    const wrapper = mount(BaseTooltip, {
      props: { text: 'Tip' },
      attachTo: document.body,
      slots: {
        default: `<template #default="{ describedby }"><button :aria-describedby="describedby">?</button></template>`,
      },
    })
    const tip = wrapper.get('[role="tooltip"]')
    expect(wrapper.get('button').attributes('aria-describedby')).toBe(tip.attributes('id'))
    expect(tip.isVisible()).toBe(false)
    await wrapper.get('span').trigger('focusin')
    expect(tip.isVisible()).toBe(true)
    await wrapper.get('span').trigger('keydown', { key: 'Escape' })
    expect(tip.isVisible()).toBe(false)
  })
})

describe('pagination', () => {
  it('windows long page lists with gaps', () => {
    expect(pageItems(1, 5)).toEqual([1, 2, 3, 4, 5])
    expect(pageItems(1, 12)).toEqual([1, 2, 'gap', 12])
    expect(pageItems(6, 12)).toEqual([1, 'gap', 5, 6, 7, 'gap', 12])
    expect(pageItems(12, 12)).toEqual([1, 'gap', 11, 12])
  })

  it('marks the current page and disables previous on the first page', async () => {
    const wrapper = mount(BasePagination, { props: { total: 3, modelValue: 1 }, global })
    expect(wrapper.get('[aria-current="page"]').text()).toBe('1')
    expect(wrapper.findAll('button')[0]!.attributes('disabled')).toBeDefined()
    await wrapper.findAll('button')[2]!.trigger('click')
    expect(wrapper.emitted('update:modelValue')?.[0]).toEqual([2])
  })
})

describe('DataTable', () => {
  const columns = [
    { key: 'name', label: 'Name', sortable: true },
    { key: 'score', label: 'Score', align: 'end' as const },
  ]
  const rows = [
    { id: 'a', name: 'Ana', score: 70 },
    { id: 'b', name: 'Ben', score: 80 },
  ]

  it('cycles sort direction and reflects it in aria-sort', async () => {
    const wrapper = mount(DataTable, {
      props: {
        caption: 'People',
        columns,
        rows,
        rowKey: 'id',
        sort: null,
        'onUpdate:sort': (v: unknown) => wrapper.setProps({ sort: v as never }),
      },
      global,
    })
    const th = () => wrapper.findAll('th')[0]!
    expect(th().attributes('aria-sort')).toBe('none')
    await th().get('button').trigger('click')
    expect(th().attributes('aria-sort')).toBe('ascending')
    await th().get('button').trigger('click')
    expect(th().attributes('aria-sort')).toBe('descending')
    expect(wrapper.findAll('th')[1]!.attributes('aria-sort')).toBeUndefined()
  })

  it('selects rows and all rows for bulk actions', async () => {
    const wrapper = mount(DataTable, {
      props: {
        caption: 'People',
        columns,
        rows,
        rowKey: 'id',
        selectable: true,
        selected: [],
        'onUpdate:selected': (v: string[]) => wrapper.setProps({ selected: v }),
      },
      global,
    })
    const boxes = () => wrapper.findAll('input[type="checkbox"]')
    await boxes()[1]!.trigger('change')
    expect(wrapper.props('selected')).toEqual(['a'])
    expect(wrapper.text()).toContain('1 selected')
    await boxes()[0]!.trigger('change')
    expect(wrapper.props('selected')).toEqual(['a', 'b'])
    await boxes()[0]!.trigger('change')
    expect(wrapper.props('selected')).toEqual([])
  })

  it('shows the empty state when there are no rows', () => {
    const wrapper = mount(DataTable, {
      props: { caption: 'People', columns, rows: [], rowKey: 'id' },
      global,
    })
    expect(wrapper.text()).toContain('None')
  })
})
