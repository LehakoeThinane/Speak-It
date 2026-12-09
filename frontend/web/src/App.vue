<script setup lang="ts">
import { useQueryClient } from '@tanstack/vue-query'
import { computed } from 'vue'
import { RouterLink, RouterView, useRouter } from 'vue-router'

import { api } from '@/api'
import { invalidateSession, useSession } from '@/api/session'
import ToastRegion from '@/components/ui/ToastRegion.vue'
import { isAdmin } from '@/router/guards'
import { usePreferencesStore } from '@/stores/preferences'

const preferences = usePreferencesStore()
const session = useSession()
const queryClient = useQueryClient()
const router = useRouter()
const admin = computed(() => isAdmin(session.data.value ?? null))
/** Learners and account holders get the learning links; staff have their own tools. */
const learner = computed(() => !!session.data.value && session.data.value.user.kind !== 'Staff')

async function signOut(): Promise<void> {
  await api.client.POST('/api/v1/auth/sign-out')
  await invalidateSession(queryClient)
  await router.push({ name: 'sign-in' })
}
</script>

<template>
  <a
    href="#main"
    class="sr-only focus:not-sr-only focus:absolute focus:start-2 focus:top-2 focus:z-10 focus:rounded focus:bg-surface focus:px-3 focus:py-2 focus:text-text"
  >
    {{ $t('app.skipToContent') }}
  </a>

  <header class="bg-header text-on-header">
    <nav
      :aria-label="$t('app.mainNavigation')"
      class="mx-auto flex max-w-5xl flex-wrap items-center justify-between gap-4 px-4 py-2"
    >
      <RouterLink to="/" class="flex min-h-11 items-center gap-2 text-xl font-bold tracking-tight">
        <span class="grid size-8 place-items-center rounded-md bg-accent text-on-accent" aria-hidden="true">
          {{ $t('app.name').charAt(0) }}
        </span>
        {{ $t('app.name') }}
      </RouterLink>

      <div class="flex flex-wrap items-center gap-2">
        <button
          type="button"
          class="min-h-11 rounded-md border border-white/40 px-3 text-sm font-medium hover:bg-white/10"
          :aria-pressed="preferences.largeText"
          @click="preferences.toggleLargeText()"
        >
          {{ $t('preferences.largerText') }}
        </button>

        <template v-if="learner">
          <RouterLink
            :to="{ name: 'catalogue' }"
            class="inline-flex min-h-11 items-center rounded-md px-3 text-sm font-medium underline hover:bg-white/10"
          >
            {{ $t('app.courses') }}
          </RouterLink>
          <RouterLink
            :to="{ name: 'my-learning' }"
            class="inline-flex min-h-11 items-center rounded-md px-3 text-sm font-medium underline hover:bg-white/10"
          >
            {{ $t('app.myLearning') }}
          </RouterLink>
        </template>
        <RouterLink
          v-if="admin"
          :to="{ name: 'admin-courses' }"
          class="inline-flex min-h-11 items-center rounded-md px-3 text-sm font-medium underline hover:bg-white/10"
        >
          {{ $t('app.adminCourses') }}
        </RouterLink>

        <button
          v-if="session.data.value"
          type="button"
          class="min-h-11 rounded-md px-3 text-sm font-medium underline hover:bg-white/10"
          @click="signOut"
        >
          {{ $t('app.signOut') }}
        </button>
        <template v-else>
          <RouterLink
            to="/sign-in"
            class="inline-flex min-h-11 items-center rounded-md px-3 text-sm font-medium underline hover:bg-white/10"
          >
            {{ $t('app.signIn') }}
          </RouterLink>
          <RouterLink
            to="/register"
            class="inline-flex min-h-11 items-center rounded-md bg-accent px-4 text-sm font-semibold text-on-accent hover:bg-accent-hover"
          >
            {{ $t('app.register') }}
          </RouterLink>
        </template>
      </div>
    </nav>
    <div class="brand-stripe" />
  </header>

  <main id="main" tabindex="-1" class="mx-auto max-w-5xl px-4 py-8">
    <RouterView />
  </main>

  <ToastRegion />
</template>
