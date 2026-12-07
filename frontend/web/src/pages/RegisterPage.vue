<script setup lang="ts">
import { useQuery } from '@tanstack/vue-query'
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink } from 'vue-router'

import { api } from '@/api'
import FormAlert from '@/components/FormAlert.vue'
import FormField from '@/components/FormField.vue'
import SubmitButton from '@/components/SubmitButton.vue'
import { useForm } from '@/composables/useForm'

type Path = 'adult' | 'guardian'

const { locale } = useI18n()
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
    .map((c) => ({ code: c.code, name: names.of(c.code) ?? c.code }))
    .sort((a, b) => a.name.localeCompare(b.name, locale.value))
})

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
  <div class="mx-auto flex max-w-md flex-col gap-6">
    <h1 class="text-2xl font-semibold text-slate-900">{{ $t('pages.register.title') }}</h1>

    <section v-if="done" class="flex flex-col gap-4" aria-live="polite">
      <h2 class="text-xl font-semibold">{{ $t('pages.register.doneTitle') }}</h2>
      <p>{{ $t('pages.register.doneBody', { email }) }}</p>
      <FormAlert v-if="resent" tone="success">{{ $t('pages.register.resent') }}</FormAlert>
      <button v-else type="button" class="self-start text-blue-700 underline" @click="resend">
        {{ $t('pages.register.resend') }}
      </button>
    </section>

    <form v-else class="flex flex-col gap-5" novalidate @submit.prevent="submit">
      <fieldset class="flex flex-col gap-3">
        <legend class="mb-2 font-medium text-slate-900">{{ $t('pages.register.whoLabel') }}</legend>
        <label
          v-for="option in ['adult', 'guardian'] as const"
          :key="option"
          :for="`path-${option}`"
          class="flex cursor-pointer items-start gap-3 rounded border p-3"
          :class="path === option ? 'border-blue-700 bg-blue-50' : 'border-slate-300'"
        >
          <input
            :id="`path-${option}`"
            v-model="path"
            type="radio"
            name="path"
            :value="option"
            class="mt-1 size-4"
            @change="form.clear()"
          />
          <span>
            <span class="block font-medium">
              {{ option === 'adult' ? $t('pages.register.forMyself') : $t('pages.register.forMyChild') }}
            </span>
            <span class="block text-sm text-slate-600">
              {{
                option === 'adult' ? $t('pages.register.forMyselfHint') : $t('pages.register.forMyChildHint')
              }}
            </span>
          </span>
        </label>
      </fieldset>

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

      <div class="flex flex-col gap-1">
        <label for="countryCode" class="font-medium text-slate-900">{{ $t('fields.country') }}</label>
        <select
          id="countryCode"
          v-model="countryCode"
          required
          autocomplete="country"
          :aria-invalid="form.fieldErrors('countryCode').length > 0"
          :aria-describedby="form.fieldErrors('countryCode').length ? 'countryCode-error' : undefined"
          class="rounded border border-slate-400 px-3 py-2"
        >
          <option value="" disabled>{{ $t('fields.chooseCountry') }}</option>
          <option v-for="country in countries" :key="country.code" :value="country.code">
            {{ country.name }}
          </option>
        </select>
        <ul v-if="form.fieldErrors('countryCode').length" id="countryCode-error" class="text-sm text-red-700">
          <li v-for="error in form.fieldErrors('countryCode')" :key="error">{{ error }}</li>
        </ul>
      </div>

      <div class="flex flex-col gap-1">
        <div class="flex items-start gap-2">
          <input
            id="acceptPolicy"
            v-model="acceptedPolicy"
            type="checkbox"
            class="mt-1 size-4"
            :aria-invalid="form.fieldErrors('privacyPolicyVersion').length > 0"
            :aria-describedby="
              form.fieldErrors('privacyPolicyVersion').length ? 'acceptPolicy-error' : undefined
            "
          />
          <label for="acceptPolicy">{{ $t('fields.acceptPolicy', { version: policyVersion }) }}</label>
        </div>
        <ul
          v-if="form.fieldErrors('privacyPolicyVersion').length"
          id="acceptPolicy-error"
          class="text-sm text-red-700"
        >
          <li v-for="error in form.fieldErrors('privacyPolicyVersion')" :key="error">{{ error }}</li>
        </ul>
      </div>

      <SubmitButton
        :pending="form.pending.value"
        :label="$t('pages.register.submit')"
        :pending-label="$t('pages.register.submitting')"
      />
    </form>

    <p class="text-slate-700">
      {{ $t('pages.register.haveAccount') }}
      <RouterLink to="/sign-in" class="text-blue-700 underline">{{ $t('app.signIn') }}</RouterLink>
    </p>
  </div>
</template>
