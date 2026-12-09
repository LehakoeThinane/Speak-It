<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink } from 'vue-router'

import { useSession } from '@/api/session'
import { isAdmin } from '@/router/guards'

const session = useSession()
const me = computed(() => session.data.value)

const isGuardian = computed(() => me.value?.account?.type === 'Guardian')
const isStaff = computed(() => me.value?.user.kind === 'Staff')
const admin = computed(() => isAdmin(me.value ?? null))
/** An adult or a child is their own (only) learner; guardians and staff are greeted by their email. */
const name = computed(() => {
  const self = isGuardian.value || isStaff.value ? undefined : me.value?.learners[0]
  return self?.displayName ?? me.value?.user.email ?? me.value?.user.userName ?? ''
})
</script>

<template>
  <div v-if="me" class="flex flex-col gap-8">
    <h1 class="text-2xl font-semibold text-text">{{ $t('pages.dashboard.welcome', { name }) }}</h1>

    <section v-if="isGuardian" aria-labelledby="children-heading" class="flex flex-col gap-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <h2 id="children-heading" class="text-xl font-semibold">{{ $t('pages.dashboard.children') }}</h2>
        <RouterLink
          to="/children/new"
          class="rounded bg-primary px-4 py-2 font-medium text-white hover:bg-primary-hover"
        >
          {{ $t('pages.dashboard.addChild') }}
        </RouterLink>
      </div>

      <p v-if="me.learners.length === 0" class="text-muted">{{ $t('pages.dashboard.noChildren') }}</p>

      <ul v-else class="flex flex-col gap-3">
        <li
          v-for="child in me.learners"
          :key="child.id"
          class="flex flex-wrap items-center justify-between gap-3 rounded border border-border p-4"
        >
          <div>
            <p class="font-medium">{{ child.displayName }}</p>
            <p class="text-sm text-muted">
              {{
                $t('pages.dashboard.childDetails', { username: child.username ?? '', year: child.birthYear })
              }}
            </p>
          </div>
          <RouterLink :to="`/children/${child.id}/pin`" class="text-primary underline">
            {{ $t('pages.dashboard.setPin', { name: child.displayName }) }}
          </RouterLink>
        </li>
      </ul>
    </section>

    <section v-else-if="isStaff" aria-labelledby="staff-heading" class="flex flex-col gap-3">
      <h2 id="staff-heading" class="text-xl font-semibold">{{ $t('pages.dashboard.staffHeading') }}</h2>
      <p class="text-muted">{{ $t('pages.dashboard.staff') }}</p>
      <RouterLink
        v-if="admin"
        :to="{ name: 'admin-courses' }"
        class="inline-flex min-h-11 items-center self-start rounded bg-primary px-4 font-medium text-on-primary hover:bg-primary-hover"
      >
        {{ $t('pages.dashboard.manageCourses') }}
      </RouterLink>
    </section>

    <section v-else aria-labelledby="courses-heading" class="flex flex-col gap-3">
      <h2 id="courses-heading" class="text-xl font-semibold">{{ $t('pages.dashboard.yourCourses') }}</h2>
      <p class="rounded border border-dashed border-border p-6 text-muted">
        {{ $t('pages.dashboard.noCourses') }}
      </p>
    </section>
  </div>
  <p v-else role="status">{{ $t('common.loading') }}</p>
</template>
