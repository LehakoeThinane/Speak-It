import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { createI18n } from 'vue-i18n'
import { createMemoryHistory, createRouter } from 'vue-router'

import BaseAvatar from '@/components/ui/BaseAvatar.vue'
import BaseBreadcrumbs from '@/components/ui/BaseBreadcrumbs.vue'
import BaseTabs from '@/components/ui/BaseTabs.vue'
import ErrorState from '@/components/ui/ErrorState.vue'
import ProgressBar from '@/components/ui/ProgressBar.vue'
import ProgressRing from '@/components/ui/ProgressRing.vue'

const i18n = createI18n({
  legacy: false,
  locale: 'en',
  messages: {
    en: {
      ui: {
        percent: '{value}%',
        breadcrumbs: 'Breadcrumb',
        errorTitle: 'Oops',
        errorBody: 'Failed',
        retry: 'Try again',
      },
    },
  },
})
const router = createRouter({
  history: createMemoryHistory(),
  routes: [{ path: '/:p(.*)*', component: { template: '<div/>' } }],
})
const global = { plugins: [i18n, router] }

const tabs = [
  { value: 'a', label: 'A' },
  { value: 'b', label: 'B' },
  { value: 'c', label: 'C' },
]

describe('BaseTabs', () => {
  it('marks the selected tab and links it to the panel', () => {
    const wrapper = mount(BaseTabs, { props: { id: 't', label: 'Tabs', tabs, modelValue: 'b' }, global })
    const b = wrapper.get('#t-tab-b')
    expect(b.attributes('aria-selected')).toBe('true')
    expect(b.attributes('tabindex')).toBe('0')
    expect(wrapper.get('#t-tab-a').attributes('tabindex')).toBe('-1')
    expect(wrapper.get('[role="tabpanel"]').attributes('aria-labelledby')).toBe('t-tab-b')
  })

  it('moves with arrows (wrapping), Home and End', async () => {
    const wrapper = mount(BaseTabs, {
      props: {
        id: 't',
        label: 'Tabs',
        tabs,
        modelValue: 'a',
        'onUpdate:modelValue': (v: string) => wrapper.setProps({ modelValue: v }),
      },
      global,
    })
    await wrapper.get('#t-tab-a').trigger('keydown', { key: 'ArrowLeft' })
    expect(wrapper.props('modelValue')).toBe('c')
    await wrapper.get('#t-tab-c').trigger('keydown', { key: 'ArrowRight' })
    expect(wrapper.props('modelValue')).toBe('a')
    await wrapper.get('#t-tab-a').trigger('keydown', { key: 'End' })
    expect(wrapper.props('modelValue')).toBe('c')
    await wrapper.get('#t-tab-c').trigger('keydown', { key: 'Home' })
    expect(wrapper.props('modelValue')).toBe('a')
  })
})

describe('ProgressBar and ProgressRing', () => {
  it('expose a clamped, rounded value to assistive tech', () => {
    const bar = mount(ProgressBar, { props: { value: 7, max: 9, label: 'Unit 1' }, global })
    const meter = bar.get('[role="progressbar"]')
    expect(meter.attributes('aria-valuenow')).toBe('78')
    expect(meter.attributes('aria-label')).toBe('Unit 1')
    expect(bar.text()).toContain('78%')

    const ring = mount(ProgressRing, { props: { value: 140, label: 'Course' }, global })
    expect(ring.get('[role="progressbar"]').attributes('aria-valuenow')).toBe('100')
  })
})

describe('BaseAvatar', () => {
  it('shows up to two initials and is hidden from screen readers unless labelled', () => {
    const plain = mount(BaseAvatar, { props: { name: 'thandi grace mokoena' } })
    expect(plain.text()).toBe('TG')
    expect(plain.attributes('aria-hidden')).toBe('true')

    // Punctuation and symbol-only words are skipped; letters in any script count.
    expect(mount(BaseAvatar, { props: { name: 'Thandi (demo adult)' } }).text()).toBe('TD')
    expect(mount(BaseAvatar, { props: { name: '- علي حسن' } }).text()).toBe('عح')

    const labelled = mount(BaseAvatar, { props: { name: 'Lerato', labelled: true } })
    expect(labelled.attributes('role')).toBe('img')
    expect(labelled.attributes('aria-label')).toBe('Lerato')
  })
})

describe('BaseBreadcrumbs', () => {
  it('links every item but the last, which is the current page', () => {
    const wrapper = mount(BaseBreadcrumbs, {
      props: { items: [{ label: 'Home', to: '/' }, { label: 'Course', to: '/c' }, { label: 'Lesson' }] },
      global,
    })
    expect(wrapper.findAll('a')).toHaveLength(2)
    expect(wrapper.get('li:last-child [aria-current="page"]').text()).toBe('Lesson')
    expect(wrapper.get('nav').attributes('aria-label')).toBe('Breadcrumb')
  })
})

describe('ErrorState', () => {
  it('is announced and emits retry', async () => {
    const wrapper = mount(ErrorState, { global })
    expect(wrapper.attributes('role')).toBe('alert')
    await wrapper.get('button').trigger('click')
    expect(wrapper.emitted('retry')).toHaveLength(1)
  })
})
