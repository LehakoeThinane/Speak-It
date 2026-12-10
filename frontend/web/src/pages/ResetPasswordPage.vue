<script setup lang="ts">
import { computed, ref } from 'vue'
import { RouterLink, useRoute } from 'vue-router'

import { api } from '@/api'
import FormAlert from '@/components/FormAlert.vue'
import FormField from '@/components/FormField.vue'
import SubmitButton from '@/components/SubmitButton.vue'
import { useForm } from '@/composables/useForm'

const route = useRoute()
const form = useForm()
const newPassword = ref('')
const confirmPassword = ref('')
const done = ref(false)

const userId = computed(() => (typeof route.query.userId === 'string' ? route.query.userId : ''))
const token = computed(() => (typeof route.query.token === 'string' ? route.query.token : ''))

async function submit(): Promise<void> {
  if (newPassword.value !== confirmPassword.value) {
    form.fail('passwords_do_not_match', 'confirmPassword')
    return
  }
  done.value = await form.run(() =>
    api.client.POST('/api/v1/auth/reset-password', {
      body: { userId: userId.value, token: token.value, newPassword: newPassword.value },
    }),
  )
}
</script>

<template>
  <div
    class="glass-strong mx-auto mt-2 flex max-w-md flex-col gap-6 rounded-3xl p-6 shadow-[var(--shadow-glass),var(--shadow-glow-primary)] sm:mt-6 sm:p-8"
  >
    <h1 class="text-2xl font-semibold text-text">{{ $t('pages.resetPassword.title') }}</h1>

    <FormAlert v-if="!userId || !token">{{ $t('pages.resetPassword.missingLink') }}</FormAlert>

    <FormAlert v-else-if="done" tone="success">{{ $t('pages.resetPassword.done') }}</FormAlert>

    <form v-else class="flex flex-col gap-4" novalidate @submit.prevent="submit">
      <FormAlert v-if="form.formError()">{{ form.formError() }}</FormAlert>
      <FormField
        id="newPassword"
        v-model="newPassword"
        :label="$t('fields.newPassword')"
        :hint="$t('fields.passwordHint')"
        type="password"
        autocomplete="new-password"
        required
        :errors="form.fieldErrors('newPassword')"
      />
      <FormField
        id="confirmPassword"
        v-model="confirmPassword"
        :label="$t('fields.confirmPassword')"
        type="password"
        autocomplete="new-password"
        required
        :errors="form.fieldErrors('confirmPassword')"
      />
      <SubmitButton
        :pending="form.pending.value"
        :label="$t('pages.resetPassword.submit')"
        :pending-label="$t('pages.resetPassword.submitting')"
      />
    </form>

    <RouterLink to="/sign-in" class="text-primary underline">{{ $t('app.signIn') }}</RouterLink>
  </div>
</template>
