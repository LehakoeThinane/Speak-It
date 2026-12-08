import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'

import BaseButton from '@/components/ui/BaseButton.vue'

describe('BaseButton', () => {
  it('renders its label and emits click', async () => {
    const wrapper = mount(BaseButton, { slots: { default: 'Continue' } })
    await wrapper.trigger('click')
    expect(wrapper.text()).toBe('Continue')
    expect(wrapper.attributes('type')).toBe('button')
    expect(wrapper.emitted('click')).toHaveLength(1)
  })

  it('while loading is busy, shows the loading label and ignores clicks', async () => {
    const wrapper = mount(BaseButton, {
      props: { loading: true, loadingLabel: 'Saving…' },
      slots: { default: 'Save' },
    })
    await wrapper.trigger('click')
    expect(wrapper.attributes('aria-busy')).toBe('true')
    expect(wrapper.text()).toBe('Saving…')
    expect(wrapper.emitted('click')).toBeUndefined()
    expect(wrapper.attributes('disabled')).toBeUndefined() // stays focusable
  })

  it('is disabled when asked and is at least 44 px tall in every size', () => {
    const md = mount(BaseButton, { props: { disabled: true } })
    const lg = mount(BaseButton, { props: { size: 'lg' } })
    expect(md.attributes('disabled')).toBeDefined()
    expect(md.classes()).toContain('min-h-11')
    expect(lg.classes()).toContain('min-h-12')
  })

  it('applies the variant classes', () => {
    expect(mount(BaseButton, { props: { variant: 'accent' } }).classes()).toContain('bg-accent')
    expect(mount(BaseButton, { props: { type: 'submit' } }).attributes('type')).toBe('submit')
  })
})
