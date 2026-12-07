<script setup lang="ts">
import { useQueryClient } from '@tanstack/vue-query'
import { nextTick, ref } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'

import { api } from '@/api'
import { invalidateSession } from '@/api/session'
import FormAlert from '@/components/FormAlert.vue'
import FormField from '@/components/FormField.vue'
import SubmitButton from '@/components/SubmitButton.vue'
import { useForm } from '@/composables/useForm'
import { safeRedirect } from '@/router/guards'

type Mode = 'email' | 'child'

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

const tabs: Mode[] = ['email', 'child']
const tabRefs = ref<HTMLButtonElement[]>([])

function select(next: Mode): void {
  mode.value = next
  form.clear()
  resent.value = false
}

/** Arrow keys move between tabs (WAI-ARIA tabs pattern). */
async function onTabKey(event: KeyboardEvent): Promise<void> {
  if (event.key !== 'ArrowRight' && event.key !== 'ArrowLeft') return
  event.preventDefault()
  const index = tabs.indexOf(mode.value)
  const next = tabs[(index + (event.key === 'ArrowRight' ? 1 : tabs.length - 1)) % tabs.length] ?? 'email'
  select(next)
  await nextTick()
  tabRefs.value[tabs.indexOf(next)]?.focus()
}

async function submit(): Promise<void> {
  const ok = await form.run(() =>
    mode.value === 'email'
      ? api.client.POST('/api/v1/auth/sign-in', {
          body: { email: email.value, password: password.value, rememberMe: rememberMe.value },
        })
      : api.client.POST('/api/v1/auth/sign-in/child', { body: { username: username.value, pin: pin.value } }),
  )
  if (ok) {
    await invalidateSession(queryClient)
    await router.push(safeRedirect(route.query.redirect))
  }
}

async function resendConfirmation(): Promise<void> {
  await api.client.POST('/api/v1/auth/resend-confirmation', { body: { email: email.value } })
  resent.value = true
}
</script>

<template>
  <div class="mx-auto flex max-w-md flex-col gap-6">
    <h1 class="text-2xl font-semibold text-slate-900">{{ $t('pages.signIn.title') }}</h1>

    <div
      role="tablist"
      :aria-label="$t('pages.signIn.tabsLabel')"
      class="flex gap-2 border-b border-slate-200"
    >
      <button
        v-for="tab in tabs"
        :id="`tab-${tab}`"
        :key="tab"
        ref="tabRefs"
        type="button"
        role="tab"
        :aria-selected="mode === tab"
        :aria-controls="`panel-${tab}`"
        :tabindex="mode === tab ? 0 : -1"
        class="-mb-px border-b-2 px-3 py-2 font-medium"
        :class="mode === tab ? 'border-blue-700 text-blue-800' : 'border-transparent text-slate-600'"
        @click="select(tab)"
        @keydown="onTabKey"
      >
        {{ tab === 'email' ? $t('pages.signIn.tabEmail') : $t('pages.signIn.tabChild') }}
      </button>
    </div>

    <form
      :id="`panel-${mode}`"
      role="tabpanel"
      :aria-labelledby="`tab-${mode}`"
      class="flex flex-col gap-4"
      novalidate
      @submit.prevent="submit"
    >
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
        <div class="flex items-center gap-2">
          <input id="remember" v-model="rememberMe" type="checkbox" class="size-4" />
          <label for="remember">{{ $t('fields.rememberMe') }}</label>
        </div>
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

    <p v-if="mode === 'email'">
      <RouterLink to="/forgot-password" class="text-blue-700 underline">{{
        $t('pages.signIn.forgotPassword')
      }}</RouterLink>
    </p>
    <p v-else class="text-slate-700">{{ $t('pages.signIn.childHelp') }}</p>

    <p class="text-slate-700">
      {{ $t('pages.signIn.noAccount') }}
      <RouterLink to="/register" class="text-blue-700 underline">{{ $t('app.register') }}</RouterLink>
    </p>
  </div>
</template>
