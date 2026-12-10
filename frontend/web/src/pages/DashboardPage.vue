<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink } from 'vue-router'

import { useEnrolments } from '@/api/learning'
import { useSession } from '@/api/session'
import ContinueCard from '@/pages/learn/ContinueCard.vue'
import EnrolmentCard from '@/pages/learn/EnrolmentCard.vue'
import { isAdmin } from '@/router/guards'

const session = useSession()
const me = computed(() => session.data.value)

const isGuardian = computed(() => me.value?.user.kind === 'Holder' && me.value.account?.type === 'Guardian')
const isStaff = computed(() => me.value?.user.kind === 'Staff')
const admin = computed(() => isAdmin(me.value ?? null))
const enrolments = useEnrolments()
/** The newest few with access; "My learning" has the rest. */
const recent = computed(() => (enrolments.data.value ?? []).filter((e) => e.hasAccess).slice(0, 4))
const learnerName = (id: string) => me.value?.learners.find((l) => l.id === id)?.displayName ?? ''
/** An adult or a child is their own (only) learner; guardians and staff are greeted by their email. */
const name = computed(() => {
  const self = isGuardian.value || isStaff.value ? undefined : me.value?.learners[0]
  return self?.displayName ?? me.value?.user.email ?? me.value?.user.userName ?? ''
})
</script>

<template>
  <div v-if="me" class="flex flex-col gap-8">
    <header class="flex flex-col gap-1">
      <h1 class="text-3xl font-semibold text-text">{{ $t('pages.dashboard.welcome', { name }) }}</h1>
      <p v-if="!isStaff" class="text-lg text-muted">{{ $t('pages.dashboard.tagline') }}</p>
    </header>

    <ContinueCard
      v-if="!isStaff && recent[0]"
      :enrolment="recent[0]"
      :learner-name="isGuardian ? learnerName(recent[0].learnerId) : undefined"
    />

    <section v-if="isGuardian" aria-labelledby="children-heading" class="flex flex-col gap-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <h2 id="children-heading" class="text-xl font-semibold">{{ $t('pages.dashboard.children') }}</h2>
        <RouterLink
          to="/children/new"
          class="inline-flex min-h-11 items-center rounded-lg bg-primary px-4 font-semibold text-on-primary hover:bg-primary-hover hover:shadow-glow-primary"
        >
          {{ $t('pages.dashboard.addChild') }}
        </RouterLink>
      </div>

      <p v-if="me.learners.length === 0" class="text-muted">{{ $t('pages.dashboard.noChildren') }}</p>

      <ul v-else class="flex flex-col gap-3">
        <li
          v-for="child in me.learners"
          :key="child.id"
          class="glass flex flex-wrap items-center justify-between gap-3 rounded-2xl p-4"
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
        class="inline-flex min-h-11 items-center self-start rounded-lg bg-primary px-4 font-semibold text-on-primary hover:bg-primary-hover hover:shadow-glow-primary"
      >
        {{ $t('pages.dashboard.manageCourses') }}
      </RouterLink>
    </section>

    <section v-if="!isStaff" aria-labelledby="courses-heading" class="flex flex-col gap-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <h2 id="courses-heading" class="text-xl font-semibold">
          {{ isGuardian ? $t('pages.dashboard.childrenCourses') : $t('pages.dashboard.yourCourses') }}
        </h2>
        <RouterLink
          :to="{ name: recent.length > 0 ? 'my-learning' : 'catalogue' }"
          class="inline-flex min-h-11 items-center text-primary underline"
        >
          {{ recent.length > 0 ? $t('pages.dashboard.seeAll') : $t('pages.dashboard.browseCourses') }}
        </RouterLink>
      </div>
      <ul v-if="recent.length > 0" class="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
        <li v-for="enrolment in recent" :key="enrolment.id">
          <EnrolmentCard
            :enrolment="enrolment"
            :learner-name="isGuardian ? learnerName(enrolment.learnerId) : undefined"
          />
        </li>
      </ul>
      <div
        v-else-if="enrolments.data.value"
        class="glass flex flex-col items-start gap-3 rounded-2xl p-6"
      >
        <p class="text-muted">{{ $t('pages.dashboard.noCourses') }}</p>
        <RouterLink
          :to="{ name: 'catalogue' }"
          class="inline-flex min-h-11 items-center rounded-lg bg-primary px-4 font-semibold text-on-primary shadow-glow-primary hover:bg-primary-hover"
        >
          {{ $t('pages.dashboard.browseCourses') }}
        </RouterLink>
      </div>
    </section>
  </div>
  <p v-else role="status">{{ $t('common.loading') }}</p>
</template>
