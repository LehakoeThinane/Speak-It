<script setup lang="ts">
import { ref } from 'vue'
import { RouterLink } from 'vue-router'

import { api } from '@/api'
import FormAlert from '@/components/FormAlert.vue'
import FormField from '@/components/FormField.vue'
import SubmitButton from '@/components/SubmitButton.vue'
import { useForm } from '@/composables/useForm'

const form = useForm()
const email = ref('')
const done = ref(false)

async function submit(): Promise<void> {
  done.value = await form.run(() =>
    api.client.POST('/api/v1/auth/forgot-password', { body: { email: email.value } }),
  )
}
</script>

<template>
  <div
    class="glass-strong mx-auto mt-2 flex max-w-md flex-col gap-6 rounded-3xl p-6 shadow-[var(--shadow-glass),var(--shadow-glow-primary)] sm:mt-6 sm:p-8"
  >
    <h1 class="text-2xl font-semibold text-text">{{ $t('pages.forgotPassword.title') }}</h1>

    <FormAlert v-if="done" tone="success">{{ $t('pages.forgotPassword.done') }}</FormAlert>

    <form v-else class="flex flex-col gap-4" novalidate @submit.prevent="submit">
      <p class="text-muted">{{ $t('pages.forgotPassword.intro') }}</p>
      <FormAlert v-if="form.formError()">{{ form.formError() }}</FormAlert>
      <FormField
        id="email"
        v-model="email"
        :label="$t('fields.email')"
        type="email"
        inputmode="email"
        autocomplete="email"
        required
        :errors="form.fieldErrors('email')"
      />
      <SubmitButton
        :pending="form.pending.value"
        :label="$t('pages.forgotPassword.submit')"
        :pending-label="$t('pages.forgotPassword.submitting')"
      />
    </form>

    <p class="text-sm text-muted">{{ $t('pages.forgotPassword.childHelp') }}</p>
    <RouterLink to="/sign-in" class="text-primary underline">{{ $t('app.signIn') }}</RouterLink>
  </div>
</template>
