<script setup lang="ts" generic="T extends string">
/**
 * WAI-ARIA tabs: arrow keys, Home and End move between tabs and select them (automatic activation).
 * The active panel is rendered in the default slot, which receives the active tab's value.
 */
import { nextTick, ref } from 'vue'

export interface TabItem<V extends string> {
  value: V
  label: string
}

const props = defineProps<{ id: string; label: string; tabs: TabItem<T>[] }>()
const model = defineModel<T>({ required: true })
const buttons = ref<HTMLButtonElement[]>([])

async function onKey(event: KeyboardEvent): Promise<void> {
  const keys = ['ArrowRight', 'ArrowLeft', 'Home', 'End']
  if (!keys.includes(event.key)) return
  event.preventDefault()
  const count = props.tabs.length
  const index = props.tabs.findIndex((t) => t.value === model.value)
  // In right-to-left layouts the arrows swap, matching the visual order.
  const rtl = getComputedStyle(event.currentTarget as Element).direction === 'rtl'
  const forward = (event.key === 'ArrowRight') !== rtl
  const next =
    event.key === 'Home' ? 0 : event.key === 'End' ? count - 1 : (index + (forward ? 1 : count - 1)) % count
  model.value = props.tabs[next]!.value
  await nextTick()
  buttons.value[next]?.focus()
}
</script>

<template>
  <div class="flex flex-col gap-4">
    <div role="tablist" :aria-label="label" class="flex gap-1 overflow-x-auto border-b border-border">
      <button
        v-for="tab in tabs"
        :id="`${id}-tab-${tab.value}`"
        :key="tab.value"
        ref="buttons"
        type="button"
        role="tab"
        :aria-selected="model === tab.value"
        :aria-controls="`${id}-panel`"
        :tabindex="model === tab.value ? 0 : -1"
        :class="[
          '-mb-px min-h-11 shrink-0 rounded-t-lg border-b-3 px-4 font-semibold transition-colors duration-150 hover:bg-surface-muted/60',
          model === tab.value
            ? 'border-primary text-primary [text-shadow:0_0_18px_color-mix(in_srgb,var(--es-primary)_45%,transparent)]'
            : 'border-transparent text-muted hover:border-border hover:text-text',
        ]"
        @click="model = tab.value"
        @keydown="onKey"
      >
        {{ tab.label }}
      </button>
    </div>
    <div :id="`${id}-panel`" role="tabpanel" :aria-labelledby="`${id}-tab-${model}`" tabindex="0">
      <slot :active="model" />
    </div>
  </div>
</template>
