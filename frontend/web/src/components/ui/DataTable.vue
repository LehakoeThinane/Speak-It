<script setup lang="ts" generic="Row extends Record<string, unknown>">
/**
 * A table for admin and tutor lists. Sorting, filtering and paging are controlled by the parent (they run on
 * the server), so this component only renders and reports: sort state via v-model:sort (with aria-sort on the
 * header), row selection for bulk actions via v-model:selected, and loading/empty states. Cells can be
 * customised with a slot named `cell-<key>`. On small screens the table scrolls sideways inside its frame.
 */
import { computed } from 'vue'

import type { Column, Sort } from './dataTable'
import SkeletonBlock from './SkeletonBlock.vue'

const props = withDefaults(
  defineProps<{
    caption: string
    columns: Column[]
    rows: Row[]
    rowKey: keyof Row
    selectable?: boolean
    loading?: boolean
  }>(),
  { selectable: false, loading: false },
)

const sort = defineModel<Sort | null>('sort', { default: null })
const selected = defineModel<string[]>('selected', { default: () => [] })

const keys = computed(() => props.rows.map((row) => String(row[props.rowKey])))
const allSelected = computed(
  () => keys.value.length > 0 && keys.value.every((k) => selected.value.includes(k)),
)
const someSelected = computed(() => !allSelected.value && keys.value.some((k) => selected.value.includes(k)))

function toggleSort(column: Column): void {
  if (!column.sortable) return
  sort.value =
    sort.value?.key === column.key
      ? { key: column.key, direction: sort.value.direction === 'asc' ? 'desc' : 'asc' }
      : { key: column.key, direction: 'asc' }
}

function ariaSort(column: Column): 'ascending' | 'descending' | 'none' | undefined {
  if (!column.sortable) return undefined
  if (sort.value?.key !== column.key) return 'none'
  return sort.value.direction === 'asc' ? 'ascending' : 'descending'
}

function toggleAll(): void {
  selected.value = allSelected.value
    ? selected.value.filter((k) => !keys.value.includes(k))
    : [...new Set([...selected.value, ...keys.value])]
}

function toggleRow(key: string): void {
  selected.value = selected.value.includes(key)
    ? selected.value.filter((k) => k !== key)
    : [...selected.value, key]
}
</script>

<template>
  <div class="flex flex-col gap-3">
    <div
      v-if="selectable && selected.length"
      class="flex flex-wrap items-center gap-3 rounded-md bg-surface-muted px-4 py-2"
      role="status"
    >
      <span class="font-medium">{{ $t('ui.selectedCount', { count: selected.length }) }}</span>
      <slot name="bulk-actions" :selected="selected" />
    </div>

    <div class="overflow-x-auto rounded-lg border border-border bg-surface">
      <table class="w-full border-collapse text-start" :aria-busy="loading || undefined">
        <caption class="sr-only">
          {{
            caption
          }}
        </caption>
        <thead class="bg-surface-muted text-sm">
          <tr>
            <th v-if="selectable" scope="col" class="w-12 px-3">
              <input
                type="checkbox"
                class="size-5 accent-[var(--es-primary)]"
                :aria-label="$t('ui.selectAll')"
                :checked="allSelected"
                :indeterminate="someSelected"
                @change="toggleAll"
              />
            </th>
            <th
              v-for="column in columns"
              :key="column.key"
              scope="col"
              :aria-sort="ariaSort(column)"
              :class="[
                'px-4 py-2 font-semibold text-text',
                column.align === 'end' ? 'text-end' : 'text-start',
              ]"
            >
              <button
                v-if="column.sortable"
                type="button"
                class="inline-flex min-h-11 items-center gap-1 rounded hover:text-primary"
                @click="toggleSort(column)"
              >
                {{ column.label }}
                <svg viewBox="0 0 20 20" fill="currentColor" class="size-4" aria-hidden="true">
                  <path
                    v-if="ariaSort(column) !== 'descending'"
                    d="M10 6l4 5H6l4-5Z"
                    :opacity="ariaSort(column) === 'ascending' ? 1 : 0.35"
                  />
                  <path
                    v-if="ariaSort(column) !== 'ascending'"
                    d="M10 15l-4-5h8l-4 5Z"
                    :opacity="ariaSort(column) === 'descending' ? 1 : 0.35"
                  />
                </svg>
              </button>
              <span v-else>{{ column.label }}</span>
            </th>
          </tr>
        </thead>
        <tbody>
          <template v-if="loading">
            <tr v-for="n in 3" :key="n" class="border-t border-border">
              <td :colspan="columns.length + (selectable ? 1 : 0)" class="px-4 py-3"><SkeletonBlock /></td>
            </tr>
          </template>
          <tr v-else-if="!rows.length">
            <td :colspan="columns.length + (selectable ? 1 : 0)" class="px-4 py-8 text-center text-muted">
              <slot name="empty">{{ $t('ui.noResults') }}</slot>
            </td>
          </tr>
          <template v-else>
            <tr
              v-for="row in rows"
              :key="String(row[rowKey])"
              class="border-t border-border hover:bg-surface-muted/60"
              :aria-selected="selectable ? selected.includes(String(row[rowKey])) : undefined"
            >
              <td v-if="selectable" class="px-3">
                <input
                  type="checkbox"
                  class="size-5 accent-[var(--es-primary)]"
                  :aria-label="$t('ui.selectRow', { row: String(row[columns[0]!.key] ?? row[rowKey]) })"
                  :checked="selected.includes(String(row[rowKey]))"
                  @change="toggleRow(String(row[rowKey]))"
                />
              </td>
              <td
                v-for="column in columns"
                :key="column.key"
                :class="['px-4 py-3 text-text', column.align === 'end' ? 'text-end tabular-nums' : '']"
              >
                <slot :name="`cell-${column.key}`" :row="row">{{ row[column.key] }}</slot>
              </td>
            </tr>
          </template>
        </tbody>
      </table>
    </div>
  </div>
</template>
