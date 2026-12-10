<script setup lang="ts">
import { computed, ref } from 'vue'
import { RouterLink } from 'vue-router'

import { api } from '@/api'
import { useSession } from '@/api/session'
import FormAlert from '@/components/FormAlert.vue'
import FormField from '@/components/FormField.vue'
import SubmitButton from '@/components/SubmitButton.vue'
import { useForm } from '@/composables/useForm'

const props = defineProps<{ id: string }>()

const session = useSession()
const form = useForm()
const pin = ref('')
const confirmPin = ref('')
const done = ref(false)

/** The child, from the guardian's own session. Another account's child is never in it. */
const child = computed(() => session.data.value?.learners.find((l) => l.id === props.id))

async function submit(): Promise<void> {
  if (pin.value !== confirmPin.value) {
    form.fail('pins_do_not_match', 'confirmPin')
    return
  }
  done.value = await form.run(() =>
    api.client.PUT('/api/v1/learners/{id}/pin', {
      params: { path: { id: props.id } },
      body: { pin: pin.value },
    }),
  )
}
</script>

<template>
  <div
    class="glass-strong mx-auto mt-2 flex max-w-md flex-col gap-6 rounded-3xl p-6 shadow-[var(--shadow-glass),var(--shadow-glow-primary)] sm:mt-6 sm:p-8"
  >
    <h1 class="text-2xl font-semibold text-text">{{ $t('pages.resetChildPin.title') }}</h1>

    <p v-if="session.isPending.value" role="status">{{ $t('common.loading') }}</p>

    <FormAlert v-else-if="!child">{{ $t('pages.resetChildPin.notFound') }}</FormAlert>

    <template v-else>
      <p class="text-muted">{{ $t('pages.resetChildPin.forChild', { name: child.displayName }) }}</p>

      <FormAlert v-if="done" tone="success">{{
        $t('pages.resetChildPin.done', { name: child.displayName })
      }}</FormAlert>

      <form v-else class="flex flex-col gap-4" novalidate @submit.prevent="submit">
        <FormAlert v-if="form.formError()">{{ form.formError() }}</FormAlert>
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
          :label="$t('pages.resetChildPin.submit')"
          :pending-label="$t('pages.resetChildPin.submitting')"
        />
      </form>
    </template>

    <RouterLink to="/dashboard" class="text-primary underline">{{ $t('common.backToDashboard') }}</RouterLink>
  </div>
</template>
