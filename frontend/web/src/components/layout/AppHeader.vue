<script setup lang="ts">
/**
 * Sticky glass header. Wide screens: section links and an account menu. Phones: logo only for signed-in users,
 * because the bottom tab bar carries navigation.
 */
import { onBeforeUnmount, onMounted, ref, useId, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink, useRoute } from 'vue-router'

import BaseAvatar from '@/components/ui/BaseAvatar.vue'

import AccountPanel from './AccountPanel.vue'
import { displayNameOf, isActive, useNavItems } from './nav'
import NavIcon from './NavIcon.vue'

const { t } = useI18n()
const route = useRoute()
const { me, items } = useNavItems()

const menuOpen = ref(false)
const menuId = useId()
const menuRoot = ref<HTMLElement | null>(null)
const menuButton = ref<HTMLButtonElement | null>(null)

watch(() => route.fullPath, () => (menuOpen.value = false))

function close(returnFocus: boolean): void {
  if (!menuOpen.value) return
  menuOpen.value = false
  if (returnFocus) menuButton.value?.focus()
}
function onPointerDown(event: PointerEvent): void {
  if (menuRoot.value && !menuRoot.value.contains(event.target as Node)) close(false)
}
function onKeydown(event: KeyboardEvent): void {
  if (event.key === 'Escape') close(true)
}
onMounted(() => {
  document.addEventListener('pointerdown', onPointerDown)
  document.addEventListener('keydown', onKeydown)
})
onBeforeUnmount(() => {
  document.removeEventListener('pointerdown', onPointerDown)
  document.removeEventListener('keydown', onKeydown)
})

const displayName = () => (me.value ? displayNameOf(me.value) : '')
</script>

<template>
  <header class="glass-strong sticky top-0 z-30 border-b border-border/60 pt-[env(safe-area-inset-top)]">
    <nav :aria-label="t('app.mainNavigation')" class="mx-auto flex max-w-[110rem] items-center gap-4 px-4 py-2 sm:px-6 md:grid md:grid-cols-[1fr_auto_1fr] lg:px-8">
      <RouterLink
        to="/"
        class="flex min-h-11 items-center gap-2 justify-self-start text-lg font-bold tracking-tight text-text"
      >
        <span
          class="grid size-9 place-items-center rounded-lg bg-primary text-on-primary shadow-glow-primary"
          aria-hidden="true"
        >
          {{ t('app.name').charAt(0) }}
        </span>
        <!-- Signed-out phones need the room for Sign in and Create an account; the name stays for screen readers. -->
        <span :class="!me && 'max-sm:sr-only'">{{ t('app.name') }}</span>
      </RouterLink>

      <ul v-if="items.length" class="hidden items-center justify-center gap-1 md:flex">
        <li v-for="item in items" :key="item.key">
          <RouterLink
            :to="item.to"
            :aria-current="isActive(item, route.path) ? 'page' : undefined"
            class="inline-flex min-h-11 items-center gap-2 rounded-full px-4 text-sm font-medium text-muted transition-all hover:bg-surface-muted hover:text-text aria-[current=page]:bg-primary/10 aria-[current=page]:text-primary aria-[current=page]:shadow-glow-primary"
          >
            <NavIcon :name="item.icon" />
            {{ t(item.labelKey) }}
          </RouterLink>
        </li>
      </ul>

      <div class="ms-auto flex items-center gap-2 md:col-start-3 md:justify-self-end">
        <div v-if="me" ref="menuRoot" class="relative hidden md:block">
          <button
            ref="menuButton"
            type="button"
            class="flex min-h-11 items-center gap-2 rounded-full py-1 ps-1 pe-3 text-sm font-medium text-text transition-colors hover:bg-surface-muted"
            :aria-expanded="menuOpen"
            :aria-controls="menuId"
            @click="menuOpen = !menuOpen"
          >
            <BaseAvatar :name="displayName()" size="sm" />
            <span class="max-w-40 truncate">{{ displayName() }}</span>
            <span class="sr-only">{{ t('app.accountMenu') }}</span>
            <svg viewBox="0 0 20 20" class="size-4 transition-transform" :class="menuOpen && 'rotate-180'" aria-hidden="true">
              <path d="m5 8 5 5 5-5" fill="none" stroke="currentColor" stroke-width="1.8" />
            </svg>
          </button>
          <Transition
            enter-from-class="opacity-0 -translate-y-1"
            leave-to-class="opacity-0 -translate-y-1"
            enter-active-class="transition duration-150 motion-reduce:transition-none"
            leave-active-class="transition duration-100 motion-reduce:transition-none"
          >
            <div
              v-show="menuOpen"
              :id="menuId"
              class="absolute end-0 top-full mt-2 w-80 bg-surface rounded-2xl border border-border/60 p-5 shadow-glass"
            >
              <AccountPanel :me="me" @done="menuOpen = false" />
            </div>
          </Transition>
        </div>

        <template v-else-if="!me">
          <RouterLink
            to="/sign-in"
            class="inline-flex min-h-11 items-center rounded-full px-3 text-sm font-medium whitespace-nowrap text-text hover:bg-surface-muted sm:px-4"
          >
            {{ t('app.signIn') }}
          </RouterLink>
          <RouterLink
            to="/register"
            class="inline-flex min-h-11 items-center rounded-full bg-primary px-4 text-sm font-semibold whitespace-nowrap text-on-primary shadow-glow-primary transition-transform hover:-translate-y-px motion-reduce:transform-none"
          >
            {{ t('app.register') }}
          </RouterLink>
        </template>
      </div>
    </nav>
  </header>
</template>
