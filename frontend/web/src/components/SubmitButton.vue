<script setup lang="ts">
/** The main button of a form. Shows a busy label while the request runs and can't be pressed twice. */
import BaseButton from '@/components/ui/BaseButton.vue'

defineProps<{ pending: boolean; label: string; pendingLabel: string }>()
</script>

<template>
  <BaseButton type="submit" size="lg" block :loading="pending" :loading-label="pendingLabel">
    {{ label }}
  </BaseButton>
</template>
