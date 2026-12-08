import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { createI18n } from 'vue-i18n'

import FormField from '@/components/FormField.vue'
import BaseCheckbox from '@/components/ui/BaseCheckbox.vue'
import BaseRadioGroup from '@/components/ui/BaseRadioGroup.vue'
import BaseSelect from '@/components/ui/BaseSelect.vue'
import BaseTextarea from '@/components/ui/BaseTextarea.vue'

const i18n = createI18n({
  legacy: false,
  locale: 'en',
  messages: { en: { ui: { charactersLeft: '{count} characters left' } } },
})

describe('FormField', () => {
  it('links the label, hint and errors for screen readers', () => {
    const wrapper = mount(FormField, {
      props: { id: 'name', label: 'Name', hint: 'First name', errors: ['Enter your name.'], modelValue: '' },
    })
    const input = wrapper.get('input')
    expect(wrapper.get('label').attributes('for')).toBe('name')
    expect(input.attributes('aria-invalid')).toBe('true')
    expect(input.attributes('aria-describedby')).toBe('name-hint name-error')
    expect(wrapper.get('#name-error').text()).toContain('Enter your name.')
    expect(input.classes()).toContain('border-danger')
  })

  it('has no describedby or invalid state when clean, and updates the model', async () => {
    const wrapper = mount(FormField, { props: { id: 'n', label: 'Name', modelValue: '' } })
    const input = wrapper.get('input')
    expect(input.attributes('aria-describedby')).toBeUndefined()
    expect(input.attributes('aria-invalid')).toBe('false')
    await input.setValue('Thandi')
    expect(wrapper.emitted('update:modelValue')?.[0]).toEqual(['Thandi'])
  })
})

describe('BaseSelect', () => {
  it('renders a disabled placeholder and the options, and reports errors', async () => {
    const wrapper = mount(BaseSelect, {
      props: {
        id: 'level',
        label: 'Level',
        placeholder: 'Choose',
        options: [{ value: 'A1', label: 'A1' }],
        errors: ['Choose a level.'],
        modelValue: '',
      },
    })
    const options = wrapper.findAll('option')
    expect(options).toHaveLength(2)
    expect(options[0]!.attributes('disabled')).toBeDefined()
    expect(wrapper.get('select').attributes('aria-describedby')).toBe('level-error')
    await wrapper.get('select').setValue('A1')
    expect(wrapper.emitted('update:modelValue')?.[0]).toEqual(['A1'])
  })
})

describe('BaseTextarea', () => {
  it('shows a live count of characters left', () => {
    const wrapper = mount(BaseTextarea, {
      props: { id: 'note', label: 'Note', maxlength: 10, modelValue: 'abc' },
      global: { plugins: [i18n] },
    })
    const count = wrapper.get('[aria-live="polite"]')
    expect(count.text()).toBe('7 characters left')
  })
})

describe('BaseCheckbox', () => {
  it('toggles the model and wires up errors', async () => {
    const wrapper = mount(BaseCheckbox, {
      props: { id: 'agree', label: 'I agree', errors: ['Tick the box.'], modelValue: false },
    })
    const box = wrapper.get('input')
    expect(box.attributes('aria-describedby')).toBe('agree-error')
    await box.setValue(true)
    expect(wrapper.emitted('update:modelValue')?.[0]).toEqual([true])
    expect(wrapper.get('label').text()).toBe('I agree')
  })
})

describe('BaseRadioGroup', () => {
  it('groups radios under a legend and selects by value', async () => {
    const wrapper = mount(BaseRadioGroup, {
      props: {
        name: 'pace',
        legend: 'Pace',
        layout: 'card',
        options: [
          { value: 'relaxed', label: 'Relaxed', description: '1 hour' },
          { value: 'steady', label: 'Steady' },
        ],
        modelValue: 'relaxed',
      },
    })
    expect(wrapper.get('legend').text()).toBe('Pace')
    const radios = wrapper.findAll('input[type="radio"]')
    expect(radios).toHaveLength(2)
    expect((radios[0]!.element as HTMLInputElement).checked).toBe(true)
    await radios[1]!.setValue(true)
    expect(wrapper.emitted('update:modelValue')?.[0]).toEqual(['steady'])
  })
})
