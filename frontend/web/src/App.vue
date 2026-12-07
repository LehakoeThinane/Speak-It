<script setup lang="ts">
import { useQueryClient } from '@tanstack/vue-query'
import { RouterLink, RouterView, useRouter } from 'vue-router'

import { api } from '@/api'
import { invalidateSession, useSession } from '@/api/session'
import { usePreferencesStore } from '@/stores/preferences'

const preferences = usePreferencesStore()
const session = useSession()
const queryClient = useQueryClient()
const router = useRouter()

async function signOut(): Promise<void> {
  await api.client.POST('/api/v1/auth/sign-out')
  await invalidateSession(queryClient)
  await router.push({ name: 'sign-in' })
}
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
      class="mx-auto flex max-w-5xl flex-wrap items-center justify-between gap-4 px-4 py-3"
    >
      <RouterLink to="/" class="text-lg font-semibold text-slate-900">{{ $t('app.name') }}</RouterLink>

      <div class="flex flex-wrap items-center gap-3">
        <button
          type="button"
          class="rounded border border-slate-300 px-3 py-1.5 text-sm text-slate-800 hover:bg-slate-100"
          :aria-pressed="preferences.largeText"
          @click="preferences.toggleLargeText()"
        >
          {{ $t('preferences.largerText') }}
        </button>

        <button
          v-if="session.data.value"
          type="button"
          class="rounded px-3 py-1.5 text-sm text-slate-800 underline hover:bg-slate-100"
          @click="signOut"
        >
          {{ $t('app.signOut') }}
        </button>
        <RouterLink v-else to="/sign-in" class="px-3 py-1.5 text-sm text-blue-700 underline">
          {{ $t('app.signIn') }}
        </RouterLink>
      </div>
    </nav>
  </header>

  <main id="main" tabindex="-1" class="mx-auto max-w-5xl px-4 py-8">
    <RouterView />
  </main>
</template>
