<script setup lang="ts">
/**
 * Page navigation: previous/next plus page numbers with ellipses. The current page has aria-current.
 */
import { computed } from 'vue'

import IconButton from './IconButton.vue'
import { pageItems } from './pagination'

const props = defineProps<{ total: number }>()
const page = defineModel<number>({ required: true })
const items = computed(() => pageItems(page.value, props.total))
</script>

<template>
  <nav v-if="total > 1" :aria-label="$t('ui.pagination')">
    <ul class="flex flex-wrap items-center gap-1">
      <li>
        <IconButton :label="$t('ui.previousPage')" :disabled="page <= 1" @click="page--">
          <svg viewBox="0 0 20 20" fill="currentColor" class="size-5 rtl:rotate-180" aria-hidden="true">
            <path
              fill-rule="evenodd"
              d="M12.8 5.2a.75.75 0 0 1 0 1.06L9.06 10l3.74 3.74a.75.75 0 1 1-1.06 1.06l-4.27-4.27a.75.75 0 0 1 0-1.06l4.27-4.27a.75.75 0 0 1 1.06 0Z"
              clip-rule="evenodd"
            />
          </svg>
        </IconButton>
      </li>
      <li v-for="(item, index) in items" :key="index">
        <span v-if="item === 'gap'" class="px-2 text-muted" aria-hidden="true">{{ $t('ui.ellipsis') }}</span>
        <button
          v-else
          type="button"
          :aria-current="item === page ? 'page' : undefined"
          :aria-label="$t('ui.page', { page: item })"
          :class="[
            'min-h-11 min-w-11 rounded-md px-2 font-semibold transition-colors duration-150',
            item === page ? 'bg-primary text-on-primary' : 'text-text hover:bg-surface-muted',
          ]"
          @click="page = item"
        >
          {{ item }}
        </button>
      </li>
      <li>
        <IconButton :label="$t('ui.nextPage')" :disabled="page >= total" @click="page++">
          <svg viewBox="0 0 20 20" fill="currentColor" class="size-5 rtl:rotate-180" aria-hidden="true">
            <path
              fill-rule="evenodd"
              d="M7.2 14.8a.75.75 0 0 1 0-1.06L10.94 10 7.2 6.26a.75.75 0 1 1 1.06-1.06l4.27 4.27a.75.75 0 0 1 0 1.06L8.26 14.8a.75.75 0 0 1-1.06 0Z"
              clip-rule="evenodd"
            />
          </svg>
        </IconButton>
      </li>
    </ul>
  </nav>
</template>
