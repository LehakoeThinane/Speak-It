import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { createPinia } from 'pinia'
import { createApp } from 'vue'

import { setUnauthorizedHandler } from '@/api'
import { sessionQueryKey } from '@/api/session'
import { i18n } from '@/i18n'
import { createAppRouter } from '@/router'

import App from './App.vue'
import './style.css'

const queryClient = new QueryClient({
  defaultOptions: { queries: { retry: 1, refetchOnWindowFocus: false } },
})
const router = createAppRouter(queryClient)

// The session ended on the server (expired, password changed elsewhere): forget it and go to sign-in.
setUnauthorizedHandler(() => {
  queryClient.setQueryData(sessionQueryKey, null)
  const current = router.currentRoute.value
  if (current.name !== 'sign-in') {
    void router.push({ name: 'sign-in', query: { redirect: current.fullPath } })
  }
})

createApp(App).use(createPinia()).use(i18n).use(VueQueryPlugin, { queryClient }).use(router).mount('#app')
