<script setup lang="ts">
/** A version's status (Draft, In review, Published, Retired) as a coloured badge with a text label. */
import { computed } from 'vue'

import BaseBadge from '@/components/ui/BaseBadge.vue'

const props = defineProps<{ status: string }>()

const tone = computed(() => {
  switch (props.status) {
    case 'Draft':
      return 'warm'
    case 'InReview':
      return 'info'
    case 'Published':
      return 'success'
    default:
      return 'neutral'
  }
})
</script>

<template>
  <BaseBadge :tone="tone">{{ $t(`pages.admin.status.${status}`) }}</BaseBadge>
</template>
