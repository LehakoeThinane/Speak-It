<script setup lang="ts">
/**
 * Staff turn on two-factor sign-in: scan the QR code (or type the key), confirm with a code, then save the
 * recovery codes, which are shown once.
 */
import { useQuery, useQueryClient } from '@tanstack/vue-query'
import { toDataURL } from 'qrcode'
import { computed, ref, watch } from 'vue'
import { useRouter } from 'vue-router'

import { api } from '@/api'
import { invalidateSession } from '@/api/session'
import FormAlert from '@/components/FormAlert.vue'
import FormField from '@/components/FormField.vue'
import SubmitButton from '@/components/SubmitButton.vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import BaseCard from '@/components/ui/BaseCard.vue'
import BaseCheckbox from '@/components/ui/BaseCheckbox.vue'
import ErrorState from '@/components/ui/ErrorState.vue'
import SkeletonBlock from '@/components/ui/SkeletonBlock.vue'
import { useForm } from '@/composables/useForm'

const router = useRouter()
const queryClient = useQueryClient()
const form = useForm()
const code = ref('')
const recoveryCodes = ref<string[]>([])
const saved = ref(false)
const qr = ref('')

const status = useQuery({
  queryKey: ['two-factor'],
  queryFn: async () => {
    const { data, response } = await api.client.GET('/api/v1/auth/two-factor')
    if (!data) throw new Error(`HTTP ${response.status}`)
    return data
  },
})

watch(
  () => status.data.value?.authenticatorUri,
  async (uri) => {
    qr.value = uri ? await toDataURL(uri, { margin: 1, width: 200 }) : ''
  },
  { immediate: true },
)

const recoveryText = computed(() => recoveryCodes.value.join('\n'))

async function enable(): Promise<void> {
  let codes: string[] = []
  const ok = await form.run(async () => {
    const result = await api.client.POST('/api/v1/auth/two-factor/enable', { body: { code: code.value } })
    codes = result.data?.recoveryCodes ?? []
    return result
  })
  if (ok) {
    recoveryCodes.value = codes
    await invalidateSession(queryClient)
  }
}

function download(): void {
  const url = URL.createObjectURL(new Blob([recoveryText.value], { type: 'text/plain' }))
  const link = document.createElement('a')
  link.href = url
  link.download = 'recovery-codes.txt'
  link.click()
  URL.revokeObjectURL(url)
}

async function finish(): Promise<void> {
  await router.push({ name: 'dashboard' })
}
</script>

<template>
  <div class="mx-auto flex max-w-xl flex-col gap-6">
    <h1 class="text-2xl font-semibold text-text">{{ $t('pages.twoFactorSetup.title') }}</h1>

    <BaseCard v-if="status.isPending.value"><SkeletonBlock :lines="4" /></BaseCard>
    <ErrorState v-else-if="status.isError.value" @retry="status.refetch()" />

    <BaseCard v-else-if="recoveryCodes.length" class="flex flex-col gap-4">
      <FormAlert tone="success">{{ $t('pages.twoFactorSetup.enabled') }}</FormAlert>
      <h2 class="text-lg font-semibold">{{ $t('pages.twoFactorSetup.recoveryTitle') }}</h2>
      <p class="text-muted">{{ $t('pages.twoFactorSetup.recoveryBody') }}</p>
      <ul
        class="grid grid-cols-2 gap-2 rounded-md bg-surface-muted p-4 font-mono"
        :aria-label="$t('pages.twoFactorSetup.recoveryTitle')"
      >
        <li v-for="item in recoveryCodes" :key="item">{{ item }}</li>
      </ul>
      <BaseButton variant="secondary" class="self-start" @click="download">{{
        $t('pages.twoFactorSetup.download')
      }}</BaseButton>
      <BaseCheckbox id="saved" v-model="saved" :label="$t('pages.twoFactorSetup.saved')" />
      <BaseButton :disabled="!saved" @click="finish">{{ $t('pages.twoFactorSetup.continue') }}</BaseButton>
    </BaseCard>

    <BaseCard v-else-if="status.data.value?.enabled" class="flex flex-col gap-3">
      <FormAlert tone="success">{{ $t('pages.twoFactorSetup.alreadyOn') }}</FormAlert>
      <BaseButton class="self-start" @click="finish">{{ $t('pages.twoFactorSetup.continue') }}</BaseButton>
    </BaseCard>

    <BaseCard v-else class="flex flex-col gap-5">
      <p class="text-muted">{{ $t('pages.twoFactorSetup.intro') }}</p>
      <ol class="flex list-decimal flex-col gap-4 ps-5">
        <li>
          <p>{{ $t('pages.twoFactorSetup.step1') }}</p>
        </li>
        <li class="flex flex-col gap-3">
          <p>{{ $t('pages.twoFactorSetup.step2') }}</p>
          <img
            v-if="qr"
            :src="qr"
            :alt="$t('pages.twoFactorSetup.qrAlt')"
            width="200"
            height="200"
            class="rounded-md border border-border bg-white"
          />
          <p class="text-sm text-muted">{{ $t('pages.twoFactorSetup.keyInstead') }}</p>
          <code class="self-start rounded-md bg-surface-muted px-3 py-2 font-mono text-base tracking-wider">{{
            status.data.value?.sharedKey
          }}</code>
        </li>
        <li>
          <form class="flex flex-col gap-4" novalidate @submit.prevent="enable">
            <FormAlert v-if="form.formError()">{{ form.formError() }}</FormAlert>
            <FormField
              id="code"
              v-model="code"
              :label="$t('pages.twoFactorSetup.step3')"
              inputmode="numeric"
              autocomplete="one-time-code"
              :maxlength="7"
              required
              :errors="form.fieldErrors('code')"
            />
            <SubmitButton
              :pending="form.pending.value"
              :label="$t('pages.twoFactorSetup.submit')"
              :pending-label="$t('pages.twoFactorSetup.submitting')"
            />
          </form>
        </li>
      </ol>
    </BaseCard>
  </div>
</template>
