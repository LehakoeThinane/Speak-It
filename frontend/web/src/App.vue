<script setup lang="ts">
import { RouterLink, RouterView } from 'vue-router'

import { usePreferencesStore } from '@/stores/preferences'

const preferences = usePreferencesStore()
</script>

<template>
  <a
    href="#main"
    class="sr-only focus:not-sr-only focus:absolute focus:start-2 focus:top-2 focus:rounded focus:bg-white focus:px-3 focus:py-2"
  >
    {{ $t('app.skipToContent') }}
  </a>

  <header class="border-b border-slate-200 bg-white">
    <nav
      :aria-label="$t('app.mainNavigation')"
      class="mx-auto flex max-w-5xl items-center justify-between gap-4 px-4 py-3"
    >
      <RouterLink to="/" class="text-lg font-semibold text-slate-900">{{ $t('app.name') }}</RouterLink>

      <button
        type="button"
        class="rounded border border-slate-300 px-3 py-1.5 text-sm text-slate-800 hover:bg-slate-100"
        :aria-pressed="preferences.largeText"
        @click="preferences.toggleLargeText()"
      >
        {{ $t('preferences.largerText') }}
      </button>
    </nav>
  </header>

  <main id="main" tabindex="-1" class="mx-auto max-w-5xl px-4 py-8">
    <RouterView />
  </main>
</template>
