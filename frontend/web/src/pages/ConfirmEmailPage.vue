<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { RouterLink, useRoute } from 'vue-router'

import { api } from '@/api'
import FormAlert from '@/components/FormAlert.vue'

/** Opened from the link in the confirmation email: confirms straight away. */
const route = useRoute()
const state = ref<'working' | 'done' | 'failed'>('working')

onMounted(async () => {
  const userId = route.query.userId
  const token = route.query.token
  if (typeof userId !== 'string' || typeof token !== 'string') {
    state.value = 'failed'
    return
  }
  try {
    const { response } = await api.client.POST('/api/v1/auth/confirm-email', { body: { userId, token } })
    state.value = response.ok ? 'done' : 'failed'
  } catch {
    state.value = 'failed'
  }
})
</script>

<template>
  <div
    class="glass-strong mx-auto mt-2 flex max-w-md flex-col gap-6 rounded-3xl p-6 shadow-[var(--shadow-glass),var(--shadow-glow-primary)] sm:mt-6 sm:p-8"
  >
    <h1 class="text-2xl font-semibold text-text">{{ $t('pages.confirmEmail.title') }}</h1>
    <p v-if="state === 'working'" role="status">{{ $t('pages.confirmEmail.working') }}</p>
    <FormAlert v-else-if="state === 'done'" tone="success">{{ $t('pages.confirmEmail.done') }}</FormAlert>
    <FormAlert v-else>{{ $t('pages.confirmEmail.failed') }}</FormAlert>
    <RouterLink v-if="state !== 'working'" to="/sign-in" class="text-primary underline">{{
      $t('app.signIn')
    }}</RouterLink>
  </div>
</template>
