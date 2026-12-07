<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink } from 'vue-router'

import { useSession } from '@/api/session'

const session = useSession()
const me = computed(() => session.data.value)

const isGuardian = computed(() => me.value?.account?.type === 'Guardian')
const isStaff = computed(() => me.value?.user.kind === 'Staff')
/** An adult or a child is their own (only) learner; guardians and staff are greeted by their email. */
const name = computed(() => {
  const self = isGuardian.value || isStaff.value ? undefined : me.value?.learners[0]
  return self?.displayName ?? me.value?.user.email ?? me.value?.user.userName ?? ''
})
</script>

<template>
  <div v-if="me" class="flex flex-col gap-8">
    <h1 class="text-2xl font-semibold text-slate-900">{{ $t('pages.dashboard.welcome', { name }) }}</h1>

    <section v-if="isGuardian" aria-labelledby="children-heading" class="flex flex-col gap-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <h2 id="children-heading" class="text-xl font-semibold">{{ $t('pages.dashboard.children') }}</h2>
        <RouterLink
          to="/children/new"
          class="rounded bg-blue-700 px-4 py-2 font-medium text-white hover:bg-blue-800"
        >
          {{ $t('pages.dashboard.addChild') }}
        </RouterLink>
      </div>

      <p v-if="me.learners.length === 0" class="text-slate-700">{{ $t('pages.dashboard.noChildren') }}</p>

      <ul v-else class="flex flex-col gap-3">
        <li
          v-for="child in me.learners"
          :key="child.id"
          class="flex flex-wrap items-center justify-between gap-3 rounded border border-slate-200 p-4"
        >
          <div>
            <p class="font-medium">{{ child.displayName }}</p>
            <p class="text-sm text-slate-600">
              {{
                $t('pages.dashboard.childDetails', { username: child.username ?? '', year: child.birthYear })
              }}
            </p>
          </div>
          <RouterLink :to="`/children/${child.id}/pin`" class="text-blue-700 underline">
            {{ $t('pages.dashboard.setPin', { name: child.displayName }) }}
          </RouterLink>
        </li>
      </ul>
    </section>

    <p v-else-if="isStaff" class="text-slate-700">{{ $t('pages.dashboard.staff') }}</p>

    <section v-else aria-labelledby="courses-heading" class="flex flex-col gap-3">
      <h2 id="courses-heading" class="text-xl font-semibold">{{ $t('pages.dashboard.yourCourses') }}</h2>
      <p class="rounded border border-dashed border-slate-300 p-6 text-slate-700">
        {{ $t('pages.dashboard.noCourses') }}
      </p>
    </section>
  </div>
  <p v-else role="status">{{ $t('common.loading') }}</p>
</template>
