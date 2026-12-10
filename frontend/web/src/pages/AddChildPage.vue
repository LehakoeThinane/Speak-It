<script setup lang="ts">
import { useQueryClient } from '@tanstack/vue-query'
import { ref } from 'vue'
import { RouterLink, useRouter } from 'vue-router'

import { api } from '@/api'
import { sessionQueryKey } from '@/api/session'
import FormAlert from '@/components/FormAlert.vue'
import FormField from '@/components/FormField.vue'
import SubmitButton from '@/components/SubmitButton.vue'
import { useForm } from '@/composables/useForm'

const router = useRouter()
const queryClient = useQueryClient()
const form = useForm()

const displayName = ref('')
const birthYear = ref<number | string>('')
const username = ref('')
const pin = ref('')
const confirmPin = ref('')
const thisYear = new Date().getFullYear()

async function submit(): Promise<void> {
  if (pin.value !== confirmPin.value) {
    form.fail('pins_do_not_match', 'confirmPin')
    return
  }
  const ok = await form.run(() =>
    api.client.POST('/api/v1/learners', {
      body: {
        displayName: displayName.value,
        birthYear: Number(birthYear.value) || 0,
        username: username.value,
        pin: pin.value,
      },
    }),
  )
  if (ok) {
    await queryClient.invalidateQueries({ queryKey: sessionQueryKey })
    await router.push({ name: 'dashboard' })
  }
}
</script>

<template>
  <div
    class="glass-strong mx-auto mt-2 flex max-w-md flex-col gap-6 rounded-3xl p-6 shadow-[var(--shadow-glass),var(--shadow-glow-primary)] sm:mt-6 sm:p-8"
  >
    <h1 class="text-2xl font-semibold text-text">{{ $t('pages.addChild.title') }}</h1>
    <p class="text-muted">{{ $t('pages.addChild.intro') }}</p>

    <form class="flex flex-col gap-4" novalidate @submit.prevent="submit">
      <FormAlert v-if="form.formError()">{{ form.formError() }}</FormAlert>
      <FormField
        id="displayName"
        v-model="displayName"
        :label="$t('fields.childName')"
        :maxlength="50"
        required
        :errors="form.fieldErrors('displayName')"
      />
      <FormField
        id="birthYear"
        v-model="birthYear"
        :label="$t('fields.birthYear')"
        :hint="$t('fields.birthYearHint')"
        type="number"
        inputmode="numeric"
        :min="thisYear - 25"
        :max="thisYear"
        required
        :errors="form.fieldErrors('birthYear')"
      />
      <FormField
        id="username"
        v-model="username"
        :label="$t('fields.username')"
        :hint="$t('fields.childUsernameHint')"
        :maxlength="30"
        required
        :errors="form.fieldErrors('username')"
      />
      <FormField
        id="pin"
        v-model="pin"
        :label="$t('fields.pin')"
        :hint="$t('fields.pinHint')"
        type="password"
        inputmode="numeric"
        autocomplete="new-password"
        :maxlength="6"
        required
        :errors="form.fieldErrors('pin')"
      />
      <FormField
        id="confirmPin"
        v-model="confirmPin"
        :label="$t('fields.confirmPin')"
        type="password"
        inputmode="numeric"
        autocomplete="new-password"
        :maxlength="6"
        required
        :errors="form.fieldErrors('confirmPin')"
      />
      <SubmitButton
        :pending="form.pending.value"
        :label="$t('pages.addChild.submit')"
        :pending-label="$t('pages.addChild.submitting')"
      />
    </form>

    <RouterLink to="/dashboard" class="text-primary underline">{{ $t('common.backToDashboard') }}</RouterLink>
  </div>
</template>
