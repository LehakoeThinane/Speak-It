<script setup lang="ts">
import { useQueryClient } from '@tanstack/vue-query'
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink, useRoute, useRouter } from 'vue-router'

import { api } from '@/api'
import { invalidateSession } from '@/api/session'
import FormAlert from '@/components/FormAlert.vue'
import FormField from '@/components/FormField.vue'
import SubmitButton from '@/components/SubmitButton.vue'
import BaseCheckbox from '@/components/ui/BaseCheckbox.vue'
import BaseTabs, { type TabItem } from '@/components/ui/BaseTabs.vue'
import { useForm } from '@/composables/useForm'
import { safeRedirect } from '@/router/guards'

type Mode = 'email' | 'child'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const queryClient = useQueryClient()
const form = useForm()

const mode = ref<Mode>('email')
const email = ref('')
const password = ref('')
const rememberMe = ref(false)
const username = ref('')
const pin = ref('')
const resent = ref(false)
/** Set when the password was right and the account needs a second step (staff with two-factor). */
const needsCode = ref(false)
const useRecovery = ref(false)
const code = ref('')

const tabs = computed<TabItem<Mode>[]>(() => [
  { value: 'email', label: t('pages.signIn.tabEmail') },
  { value: 'child', label: t('pages.signIn.tabChild') },
])

watch(mode, () => {
  form.clear()
  resent.value = false
})

async function finishSignIn(): Promise<void> {
  await invalidateSession(queryClient)
  await router.push(safeRedirect(route.query.redirect))
}

async function submit(): Promise<void> {
  let twoFactorRequired = false
  const ok = await form.run(async () => {
    if (mode.value === 'child') {
      return api.client.POST('/api/v1/auth/sign-in/child', {
        body: { username: username.value, pin: pin.value },
      })
    }
    const result = await api.client.POST('/api/v1/auth/sign-in', {
      body: { email: email.value, password: password.value, rememberMe: rememberMe.value },
    })
    twoFactorRequired = result.data?.twoFactorRequired ?? false
    return result
  })
  if (!ok) return
  if (twoFactorRequired) {
    needsCode.value = true
    return
  }
  await finishSignIn()
}

async function submitCode(): Promise<void> {
  const body = {
    code: useRecovery.value ? null : code.value,
    recoveryCode: useRecovery.value ? code.value : null,
    rememberMe: rememberMe.value,
  }
  if (await form.run(() => api.client.POST('/api/v1/auth/sign-in/two-factor', { body }))) {
    await finishSignIn()
  }
}

function toggleRecovery(): void {
  useRecovery.value = !useRecovery.value
  code.value = ''
  form.clear()
}

async function resendConfirmation(): Promise<void> {
  await api.client.POST('/api/v1/auth/resend-confirmation', { body: { email: email.value } })
  resent.value = true
}
</script>

<template>
  <div
    class="glass-strong mx-auto mt-2 flex max-w-md flex-col gap-6 rounded-3xl p-6 shadow-[var(--shadow-glass),var(--shadow-glow-primary)] sm:mt-6 sm:p-8"
  >
    <h1 class="text-2xl font-semibold text-text">{{ $t('pages.signIn.title') }}</h1>

    <form v-if="needsCode" class="flex flex-col gap-4" novalidate @submit.prevent="submitCode">
      <p class="text-muted">
        {{ useRecovery ? $t('pages.signIn.recoveryIntro') : $t('pages.signIn.codeIntro') }}
      </p>
      <FormAlert v-if="form.formError()">{{ form.formError() }}</FormAlert>
      <FormField
        :id="useRecovery ? 'recoveryCode' : 'code'"
        v-model="code"
        :label="useRecovery ? $t('pages.signIn.recoveryCode') : $t('pages.signIn.code')"
        :inputmode="useRecovery ? 'text' : 'numeric'"
        autocomplete="one-time-code"
        required
        :errors="form.fieldErrors(useRecovery ? 'recoveryCode' : 'code')"
      />
      <SubmitButton
        :pending="form.pending.value"
        :label="$t('pages.signIn.submit')"
        :pending-label="$t('pages.signIn.submitting')"
      />
      <button type="button" class="min-h-11 self-start text-primary underline" @click="toggleRecovery">
        {{ useRecovery ? $t('pages.signIn.useApp') : $t('pages.signIn.useRecovery') }}
      </button>
    </form>

    <BaseTabs v-else id="signin" v-model="mode" :label="$t('pages.signIn.tabsLabel')" :tabs="tabs">
      <form class="flex flex-col gap-4" novalidate @submit.prevent="submit">
        <FormAlert v-if="form.formError()">
          <p>{{ form.formError() }}</p>
          <button
            v-if="form.problem.value?.code === 'identity.email_not_confirmed' && !resent"
            type="button"
            class="mt-2 underline"
            @click="resendConfirmation"
          >
            {{ $t('pages.signIn.resend') }}
          </button>
        </FormAlert>
        <FormAlert v-if="resent" tone="success">{{ $t('pages.signIn.resent') }}</FormAlert>

        <template v-if="mode === 'email'">
          <FormField
            id="email"
            v-model="email"
            :label="$t('fields.email')"
            type="email"
            inputmode="email"
            autocomplete="username"
            required
            :errors="form.fieldErrors('email')"
          />
          <FormField
            id="password"
            v-model="password"
            :label="$t('fields.password')"
            type="password"
            autocomplete="current-password"
            required
            :errors="form.fieldErrors('password')"
          />
          <BaseCheckbox id="remember" v-model="rememberMe" :label="$t('fields.rememberMe')" />
        </template>

        <template v-else>
          <FormField
            id="username"
            v-model="username"
            :label="$t('fields.username')"
            autocomplete="username"
            required
            :errors="form.fieldErrors('username')"
          />
          <FormField
            id="pin"
            v-model="pin"
            :label="$t('fields.pin')"
            type="password"
            inputmode="numeric"
            autocomplete="current-password"
            :maxlength="6"
            required
            :errors="form.fieldErrors('pin')"
          />
        </template>

        <SubmitButton
          :pending="form.pending.value"
          :label="$t('pages.signIn.submit')"
          :pending-label="$t('pages.signIn.submitting')"
        />
      </form>
    </BaseTabs>

    <p v-if="mode === 'email'">
      <RouterLink to="/forgot-password" class="text-primary underline">{{
        $t('pages.signIn.forgotPassword')
      }}</RouterLink>
    </p>
    <p v-else class="text-muted">{{ $t('pages.signIn.childHelp') }}</p>

    <p class="text-muted">
      {{ $t('pages.signIn.noAccount') }}
      <RouterLink to="/register" class="text-primary underline">{{ $t('app.register') }}</RouterLink>
    </p>
  </div>
</template>
