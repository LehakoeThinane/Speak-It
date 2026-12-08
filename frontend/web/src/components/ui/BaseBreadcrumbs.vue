<script setup lang="ts">
/** Where you are: a nav landmark with an ordered list; the last item is the current page (aria-current). */
import { RouterLink, type RouteLocationRaw } from 'vue-router'

export interface Crumb {
  label: string
  to?: RouteLocationRaw
}

defineProps<{ items: Crumb[] }>()
</script>

<template>
  <nav :aria-label="$t('ui.breadcrumbs')">
    <ol class="flex flex-wrap items-center gap-1 text-sm">
      <li v-for="(item, index) in items" :key="index" class="flex items-center gap-1">
        <RouterLink
          v-if="item.to && index < items.length - 1"
          :to="item.to"
          class="inline-flex min-h-11 items-center rounded px-1 text-primary underline-offset-2 hover:underline"
        >
          {{ item.label }}
        </RouterLink>
        <span v-else aria-current="page" class="px-1 font-semibold text-text">{{ item.label }}</span>
        <svg
          v-if="index < items.length - 1"
          viewBox="0 0 20 20"
          fill="currentColor"
          class="size-4 text-muted rtl:rotate-180"
          aria-hidden="true"
        >
          <path
            fill-rule="evenodd"
            d="M7.2 14.8a.75.75 0 0 1 0-1.06L10.94 10 7.2 6.26a.75.75 0 1 1 1.06-1.06l4.27 4.27a.75.75 0 0 1 0 1.06L8.26 14.8a.75.75 0 0 1-1.06 0Z"
            clip-rule="evenodd"
          />
        </svg>
      </li>
    </ol>
  </nav>
</template>
