<script setup lang="ts">
import { RouterView } from 'vue-router'

import { useSession } from '@/api/session'
import AppHeader from '@/components/layout/AppHeader.vue'
import BottomNav from '@/components/layout/BottomNav.vue'
import ToastRegion from '@/components/ui/ToastRegion.vue'

const session = useSession()
</script>

<template>
  <a
    href="#main"
    class="sr-only focus:not-sr-only focus:fixed focus:start-2 focus:top-2 focus:z-50 focus:rounded focus:bg-surface focus:px-3 focus:py-2 focus:text-text"
  >
    {{ $t('app.skipToContent') }}
  </a>

  <div class="flex min-h-dvh flex-col">
    <AppHeader />

    <main
      id="main"
      tabindex="-1"
      class="mx-auto w-full max-w-[110rem] flex-1 px-4 py-6 sm:px-6 sm:py-8 lg:px-8"
      :class="session.data.value && 'pb-28 md:pb-8'"
    >
      <RouterView />
    </main>

    <footer class="hidden py-6 text-center text-sm text-muted md:block">
      {{ $t('app.footer', { name: $t('app.name') }) }}
    </footer>
  </div>

  <BottomNav />
  <ToastRegion />
</template>
