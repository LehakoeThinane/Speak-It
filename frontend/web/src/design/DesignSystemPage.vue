<script setup lang="ts">
/** Shows every token and component in every state, in both themes (UI-1). Not routed in production builds. */
import BaseBadge, { type BadgeTone } from '@/components/ui/BaseBadge.vue'
import BaseButton, { type ButtonVariant } from '@/components/ui/BaseButton.vue'
import BaseCard from '@/components/ui/BaseCard.vue'
import { useTheme } from '@/composables/useTheme'

const { theme, toggle } = useTheme()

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
