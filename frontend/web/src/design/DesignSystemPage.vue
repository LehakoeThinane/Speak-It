<script setup lang="ts">
/** Shows every token and component in every state, in both themes (UI-1). Not routed in production builds. */
import BaseBadge, { type BadgeTone } from '@/components/ui/BaseBadge.vue'
import BaseButton, { type ButtonVariant } from '@/components/ui/BaseButton.vue'
import BaseCard from '@/components/ui/BaseCard.vue'
import FormAlert from '@/components/FormAlert.vue'
import BaseAvatar from '@/components/ui/BaseAvatar.vue'
import BaseBreadcrumbs from '@/components/ui/BaseBreadcrumbs.vue'
import BaseTabs, { type TabItem } from '@/components/ui/BaseTabs.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import ErrorState from '@/components/ui/ErrorState.vue'
import ProgressBar from '@/components/ui/ProgressBar.vue'
import ProgressRing from '@/components/ui/ProgressRing.vue'
import SkeletonBlock from '@/components/ui/SkeletonBlock.vue'
import FormField from '@/components/FormField.vue'
import BaseCheckbox from '@/components/ui/BaseCheckbox.vue'
import BaseRadioGroup, { type RadioOption } from '@/components/ui/BaseRadioGroup.vue'
import BaseSelect from '@/components/ui/BaseSelect.vue'
import BaseTextarea from '@/components/ui/BaseTextarea.vue'
import { useTheme } from '@/composables/useTheme'
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'

const { theme, toggle } = useTheme()
const { t } = useI18n()

const exampleName = ref('Thandi')
const empty = ref('')
const level = ref('')
const note = ref('')
const agree = ref(true)
const pace = ref<'relaxed' | 'steady'>('steady')
const paceList = ref<'relaxed' | 'steady'>('relaxed')
type DemoTab = 'overview' | 'notes' | 'resources'
const tab = ref<DemoTab>('overview')
const tabItems = computed<TabItem<DemoTab>[]>(() => [
  { value: 'overview', label: t('designSystem.tabOverview') },
  { value: 'notes', label: t('designSystem.tabNotes') },
  { value: 'resources', label: t('designSystem.tabResources') },
])
const crumbs = computed(() => [
  { label: t('designSystem.title'), to: '/design-system' },
  { label: t('designSystem.cardTitle'), to: '/design-system' },
  { label: t('designSystem.cardBody') },
])
const levels = ['A1', 'A2', 'B1', 'B2'].map((value) => ({ value, label: value }))
const paces = computed<RadioOption<'relaxed' | 'steady'>[]>(() => [
  { value: 'relaxed', label: t('designSystem.paceRelaxed'), description: t('designSystem.paceRelaxedHint') },
  { value: 'steady', label: t('designSystem.paceSteady'), description: t('designSystem.paceSteadyHint') },
])

const swatches = [
  'primary',
  'accent',
  'warm',
  'warm-fill',
  'success',
  'danger',
  'info',
  'header',
  'bg',
  'surface',
  'border',
  'text',
  'muted',
] as const

const variants: ButtonVariant[] = ['primary', 'accent', 'secondary', 'ghost', 'danger']
const tones: BadgeTone[] = ['neutral', 'primary', 'accent', 'warm', 'success', 'danger', 'info']
</script>

<template>
  <div class="space-y-10">
    <div class="flex flex-wrap items-center justify-between gap-4">
      <h1 class="text-3xl font-bold">{{ $t('designSystem.title') }}</h1>
      <BaseButton variant="secondary" :aria-pressed="theme === 'dark'" @click="toggle">
        {{ $t('designSystem.darkMode') }}
      </BaseButton>
    </div>

    <section aria-labelledby="ds-colours" class="space-y-4">
      <h2 id="ds-colours" class="text-2xl font-semibold">{{ $t('designSystem.colours') }}</h2>
      <div class="brand-stripe rounded-full" />
      <ul class="grid grid-cols-2 gap-3 sm:grid-cols-4 lg:grid-cols-6">
        <li v-for="name in swatches" :key="name" class="overflow-hidden rounded-md border border-border">
          <div class="h-14" :style="{ backgroundColor: `var(--es-${name})` }" />
          <code class="block bg-surface px-2 py-1 text-sm">{{ name }}</code>
        </li>
      </ul>
    </section>

    <section aria-labelledby="ds-type" class="space-y-2">
      <h2 id="ds-type" class="text-2xl font-semibold">{{ $t('designSystem.type') }}</h2>
      <p class="text-4xl font-bold">{{ $t('designSystem.sample') }}</p>
      <p class="text-3xl font-semibold">{{ $t('designSystem.sample') }}</p>
      <p class="text-2xl font-semibold">{{ $t('designSystem.sample') }}</p>
      <p class="text-xl">{{ $t('designSystem.sample') }}</p>
      <p class="text-base">{{ $t('designSystem.sample') }}</p>
      <p class="text-sm text-muted">{{ $t('designSystem.sample') }}</p>
    </section>

    <section aria-labelledby="ds-buttons" class="space-y-4">
      <h2 id="ds-buttons" class="text-2xl font-semibold">{{ $t('designSystem.buttons') }}</h2>
      <div v-for="variant in variants" :key="variant" class="flex flex-wrap items-center gap-3">
        <code class="w-24 text-sm text-muted">{{ variant }}</code>
        <BaseButton :variant="variant">{{ $t('designSystem.button') }}</BaseButton>
        <BaseButton :variant="variant" size="lg">{{ $t('designSystem.button') }}</BaseButton>
        <BaseButton :variant="variant" disabled>{{ $t('designSystem.disabled') }}</BaseButton>
        <BaseButton :variant="variant" loading :loading-label="$t('common.loading')">
          {{ $t('designSystem.button') }}
        </BaseButton>
      </div>
    </section>

    <section aria-labelledby="ds-forms" class="space-y-4">
      <h2 id="ds-forms" class="text-2xl font-semibold">{{ $t('designSystem.forms') }}</h2>
      <BaseCard class="grid gap-5 md:grid-cols-2">
        <FormField
          id="ds-name"
          v-model="exampleName"
          :label="$t('designSystem.exampleName')"
          :hint="$t('designSystem.exampleHint')"
        />
        <FormField
          id="ds-name-error"
          v-model="empty"
          :label="$t('designSystem.exampleName')"
          :errors="[$t('designSystem.exampleError')]"
        />
        <FormField
          id="ds-name-disabled"
          v-model="exampleName"
          :label="$t('designSystem.exampleName')"
          disabled
        />
        <BaseSelect
          id="ds-level"
          v-model="level"
          :label="$t('designSystem.exampleLevel')"
          :placeholder="$t('designSystem.exampleChoose')"
          :options="levels"
        />
        <BaseTextarea id="ds-note" v-model="note" :label="$t('designSystem.exampleNote')" :maxlength="200" />
        <div class="flex flex-col gap-3">
          <BaseCheckbox id="ds-agree" v-model="agree" :label="$t('designSystem.exampleAgree')" />
          <BaseCheckbox
            id="ds-agree-disabled"
            v-model="agree"
            :label="$t('designSystem.exampleAgree')"
            disabled
          />
          <BaseRadioGroup
            v-model="paceList"
            name="ds-pace-list"
            :legend="$t('designSystem.examplePace')"
            :options="paces"
          />
        </div>
        <div class="md:col-span-2">
          <BaseRadioGroup
            v-model="pace"
            name="ds-pace"
            layout="card"
            :legend="$t('designSystem.examplePace')"
            :options="paces"
          />
        </div>
      </BaseCard>
    </section>

    <section aria-labelledby="ds-alerts" class="space-y-3">
      <h2 id="ds-alerts" class="text-2xl font-semibold">{{ $t('designSystem.alerts') }}</h2>
      <FormAlert tone="error">{{ $t('designSystem.exampleError') }}</FormAlert>
      <FormAlert tone="success">{{ $t('designSystem.completed') }}</FormAlert>
      <FormAlert tone="info">{{ $t('designSystem.exampleHint') }}</FormAlert>
    </section>

    <section aria-labelledby="ds-nav" class="space-y-4">
      <h2 id="ds-nav" class="text-2xl font-semibold">{{ $t('designSystem.navigation') }}</h2>
      <BaseBreadcrumbs :items="crumbs" />
      <BaseTabs id="ds-tabs" v-model="tab" :label="$t('designSystem.navigation')" :tabs="tabItems">
        <template #default="{ active }">
          <p class="text-muted">{{ tabItems.find((t) => t.value === active)?.label }}</p>
        </template>
      </BaseTabs>
    </section>

    <section aria-labelledby="ds-progress" class="space-y-4">
      <h2 id="ds-progress" class="text-2xl font-semibold">{{ $t('designSystem.progress') }}</h2>
      <BaseCard class="grid gap-5 sm:grid-cols-[1fr_auto] sm:items-center">
        <div class="flex flex-col gap-4">
          <ProgressBar :value="35" :label="$t('designSystem.cardTitle')" />
          <ProgressBar :value="70" tone="warm" :label="$t('designSystem.inProgress')" />
          <ProgressBar :value="100" tone="success" :label="$t('designSystem.completed')" />
        </div>
        <div class="flex gap-4">
          <ProgressRing :value="42" :label="$t('designSystem.cardTitle')" />
          <ProgressRing :value="88" :size="80" :label="$t('designSystem.cardTitle')" />
        </div>
      </BaseCard>
    </section>

    <section aria-labelledby="ds-people" class="space-y-4">
      <h2 id="ds-people" class="text-2xl font-semibold">{{ $t('designSystem.people') }}</h2>
      <div class="flex items-center gap-3">
        <BaseAvatar name="Thandi Mokoena" size="sm" labelled />
        <BaseAvatar name="Lerato" labelled />
        <BaseAvatar name="Ana Souza" size="lg" labelled />
      </div>
    </section>

    <section aria-labelledby="ds-states" class="space-y-4">
      <h2 id="ds-states" class="text-2xl font-semibold">{{ $t('designSystem.states') }}</h2>
      <div class="grid gap-4 md:grid-cols-3">
        <BaseCard class="flex flex-col gap-4">
          <div class="flex items-center gap-3">
            <SkeletonBlock shape="circle" />
            <div class="flex-1"><SkeletonBlock :lines="2" /></div>
          </div>
          <SkeletonBlock shape="block" />
        </BaseCard>
        <EmptyState :title="$t('designSystem.emptyTitle')" :body="$t('designSystem.emptyBody')">
          <BaseButton variant="accent">{{ $t('designSystem.continue') }}</BaseButton>
        </EmptyState>
        <ErrorState />
      </div>
    </section>

    <section aria-labelledby="ds-badges" class="space-y-4">
      <h2 id="ds-badges" class="text-2xl font-semibold">{{ $t('designSystem.badges') }}</h2>
      <div class="flex flex-wrap gap-2">
        <BaseBadge v-for="tone in tones" :key="tone" :tone="tone">{{ tone }}</BaseBadge>
      </div>
    </section>

    <section aria-labelledby="ds-cards" class="space-y-4">
      <h2 id="ds-cards" class="text-2xl font-semibold">{{ $t('designSystem.cards') }}</h2>
      <div class="grid gap-4 sm:grid-cols-2">
        <BaseCard>
          <h3 class="text-lg font-semibold">{{ $t('designSystem.cardTitle') }}</h3>
          <p class="mt-1 text-muted">{{ $t('designSystem.cardBody') }}</p>
          <div class="mt-4 flex gap-2">
            <BaseBadge tone="success">{{ $t('designSystem.completed') }}</BaseBadge>
            <BaseBadge tone="warm">{{ $t('designSystem.inProgress') }}</BaseBadge>
          </div>
        </BaseCard>
        <BaseCard>
          <h3 class="text-lg font-semibold">{{ $t('designSystem.cardTitle') }}</h3>
          <p class="mt-1 text-muted">{{ $t('designSystem.cardBody') }}</p>
          <BaseButton class="mt-4" variant="accent">{{ $t('designSystem.continue') }}</BaseButton>
        </BaseCard>
      </div>
    </section>
  </div>
</template>
