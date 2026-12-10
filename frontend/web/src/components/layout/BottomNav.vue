<script setup lang="ts">
/** Phone navigation: a glass tab bar fixed to the bottom. The Account tab opens settings in a drawer. */
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink, useRoute } from 'vue-router'

import BaseDialog from '@/components/ui/BaseDialog.vue'

import AccountPanel from './AccountPanel.vue'
import { isActive, useNavItems } from './nav'
import NavIcon from './NavIcon.vue'

const { t } = useI18n()
const route = useRoute()
const { me, items } = useNavItems()
const accountOpen = ref(false)

const tab =
  'relative flex min-h-14 flex-1 flex-col items-center justify-center gap-0.5 rounded-xl text-xs font-medium text-muted transition-colors aria-[current=page]:text-primary'
</script>

<template>
  <nav
    v-if="me"
    :aria-label="t('app.tabNavigation')"
    class="glass-strong fixed inset-x-0 bottom-0 z-30 border-t border-border/60 px-2 pt-1 pb-[max(0.25rem,env(safe-area-inset-bottom))] md:hidden"
  >
    <ul class="mx-auto flex max-w-md gap-1">
      <li v-for="item in items" :key="item.key" class="flex flex-1">
        <RouterLink :to="item.to" :aria-current="isActive(item, route.path) ? 'page' : undefined" :class="tab">
          <span
            v-if="isActive(item, route.path)"
            class="absolute top-0 h-1 w-8 rounded-full bg-primary shadow-glow-primary"
            aria-hidden="true"
          />
          <NavIcon :name="item.icon" />
          {{ t(item.labelKey) }}
        </RouterLink>
      </li>
      <li class="flex flex-1">
        <button type="button" :class="tab" :aria-expanded="accountOpen" @click="accountOpen = true">
          <NavIcon name="account" />
          {{ t('app.account') }}
        </button>
      </li>
    </ul>
  </nav>

  <BaseDialog v-if="me" v-model:open="accountOpen" :title="t('app.account')" variant="drawer">
    <AccountPanel :me="me" @done="accountOpen = false" />
  </BaseDialog>
</template>
