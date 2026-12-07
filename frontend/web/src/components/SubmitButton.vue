<script setup lang="ts">
/** The main button of a form. Shows a busy label while the request runs and can't be pressed twice. */
defineProps<{ pending: boolean; label: string; pendingLabel: string }>()
</script>

<template>
  <button
    type="submit"
    :disabled="pending"
    :aria-busy="pending"
    class="rounded bg-blue-700 px-4 py-2 font-medium text-white hover:bg-blue-800 disabled:opacity-60"
  >
    {{ pending ? pendingLabel : label }}
  </button>
</template>
