<script setup lang="ts">
/** Shown when a list has nothing in it yet: a friendly title, a short line, and usually one next step. */
defineProps<{ title: string; body?: string }>()
</script>

<template>
  <div
    class="flex flex-col items-center gap-3 rounded-lg border border-dashed border-border px-6 py-10 text-center"
  >
    <svg viewBox="0 0 64 64" class="size-16" aria-hidden="true">
      <rect x="10" y="14" width="44" height="36" rx="6" fill="var(--es-surface-muted)" />
      <path d="M10 24h44" stroke="var(--es-border)" stroke-width="2" />
      <circle cx="22" cy="38" r="4" fill="var(--es-track-kids)" />
      <circle cx="32" cy="38" r="4" fill="var(--es-track-teens)" />
      <circle cx="42" cy="38" r="4" fill="var(--es-track-adults)" />
    </svg>
    <h3 class="text-lg font-semibold text-text">{{ title }}</h3>
    <p v-if="body" class="max-w-sm text-muted">{{ body }}</p>
    <slot />
  </div>
</template>
