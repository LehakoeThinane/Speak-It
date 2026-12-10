<script setup lang="ts">
import { useQuery } from '@tanstack/vue-query'
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink } from 'vue-router'

import { api } from '@/api'
import FormAlert from '@/components/FormAlert.vue'
import FormField from '@/components/FormField.vue'
import SubmitButton from '@/components/SubmitButton.vue'
import BaseCheckbox from '@/components/ui/BaseCheckbox.vue'
import BaseRadioGroup, { type RadioOption } from '@/components/ui/BaseRadioGroup.vue'
import BaseSelect from '@/components/ui/BaseSelect.vue'
import { useForm } from '@/composables/useForm'

type Path = 'adult' | 'guardian'

const { locale, t } = useI18n()
const form = useForm()

const path = ref<Path>('adult')
const email = ref('')
const password = ref('')
const displayName = ref('')
const birthYear = ref<number | string>('')
const countryCode = ref('')
const acceptedPolicy = ref(false)
const done = ref(false)
const resent = ref(false)

const options = useQuery({
  queryKey: ['registration-options'],
  queryFn: async () => {
    const { data, response } = await api.client.GET('/api/v1/auth/registration-options')
    if (!data) throw new Error(`HTTP ${response.status}`)
    return data
  },
  staleTime: 60 * 60_000,
})

/** Country names come from the browser in the user's language, sorted for that language. */
const countries = computed(() => {
  const names = new Intl.DisplayNames([locale.value], { type: 'region' })
  return (options.data.value?.countries ?? [])
    .map((c) => ({ value: c.code, label: names.of(c.code) ?? c.code }))
    .sort((a, b) => a.label.localeCompare(b.label, locale.value))
})

const pathOptions = computed<RadioOption<Path>[]>(() => [
  { value: 'adult', label: t('pages.register.forMyself'), description: t('pages.register.forMyselfHint') },
  {
    value: 'guardian',
    label: t('pages.register.forMyChild'),
    description: t('pages.register.forMyChildHint'),
  },
])

watch(path, () => form.clear())

const policyVersion = computed(() => options.data.value?.privacyPolicyVersion ?? '')
const thisYear = new Date().getFullYear()

async function submit(): Promise<void> {
  if (!acceptedPolicy.value) {
    form.fail('identity.policy_not_accepted', 'privacyPolicyVersion')
    return
  }

  const common = {
    email: email.value,
    password: password.value,
    countryCode: countryCode.value,
    privacyPolicyVersion: policyVersion.value,
  }
  const ok = await form.run(() =>
    path.value === 'adult'
      ? api.client.POST('/api/v1/auth/register/adult', {
          body: { ...common, displayName: displayName.value, birthYear: Number(birthYear.value) || 0 },
        })
      : api.client.POST('/api/v1/auth/register/guardian', { body: common }),
  )
  done.value = ok
}

async function resend(): Promise<void> {
  await api.client.POST('/api/v1/auth/resend-confirmation', { body: { email: email.value } })
  resent.value = true
}
</script>

<template>
  <div
    class="glass-strong mx-auto mt-2 flex max-w-md flex-col gap-6 rounded-3xl p-6 shadow-[var(--shadow-glass),var(--shadow-glow-primary)] sm:mt-6 sm:p-8"
  >
    <h1 class="text-2xl font-semibold text-text">{{ $t('pages.register.title') }}</h1>

    <section v-if="done" class="flex flex-col gap-4" aria-live="polite">
      <h2 class="text-xl font-semibold">{{ $t('pages.register.doneTitle') }}</h2>
      <p>{{ $t('pages.register.doneBody', { email }) }}</p>
      <FormAlert v-if="resent" tone="success">{{ $t('pages.register.resent') }}</FormAlert>
      <button v-else type="button" class="self-start text-primary underline" @click="resend">
        {{ $t('pages.register.resend') }}
      </button>
    </section>

    <form v-else class="flex flex-col gap-5" novalidate @submit.prevent="submit">
      <BaseRadioGroup
        v-model="path"
        name="path"
        layout="card"
        :legend="$t('pages.register.whoLabel')"
        :options="pathOptions"
      />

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
      <FormField
        id="password"
        v-model="password"
        :label="$t('fields.password')"
        :hint="$t('fields.passwordHint')"
        type="password"
        autocomplete="new-password"
        required
        :errors="form.fieldErrors('password')"
      />

      <template v-if="path === 'adult'">
        <FormField
          id="displayName"
          v-model="displayName"
          :label="$t('fields.displayName')"
          :hint="$t('fields.displayNameHint')"
          autocomplete="given-name"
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
          autocomplete="bday-year"
          :min="thisYear - 120"
          :max="thisYear"
          required
          :errors="form.fieldErrors('birthYear')"
        />
      </template>

      <BaseSelect
        id="countryCode"
        v-model="countryCode"
        :label="$t('fields.country')"
        :placeholder="$t('fields.chooseCountry')"
        :options="countries"
        autocomplete="country"
        required
        :errors="form.fieldErrors('countryCode')"
      />

      <BaseCheckbox
        id="acceptPolicy"
        v-model="acceptedPolicy"
        :label="$t('fields.acceptPolicy', { version: policyVersion })"
        :errors="form.fieldErrors('privacyPolicyVersion')"
      />

      <SubmitButton
        :pending="form.pending.value"
        :label="$t('pages.register.submit')"
        :pending-label="$t('pages.register.submitting')"
      />
    </form>

    <p class="text-muted">
      {{ $t('pages.register.haveAccount') }}
      <RouterLink to="/sign-in" class="text-primary underline">{{ $t('app.signIn') }}</RouterLink>
    </p>
  </div>
</template>
