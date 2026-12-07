<script setup lang="ts">
import { RouterLink } from 'vue-router'
</script>

<template>
  <h1 class="text-2xl font-semibold text-slate-900">{{ $t('pages.notFound.title') }}</h1>
  <p class="mt-4 text-slate-700">{{ $t('pages.notFound.body') }}</p>
  <RouterLink to="/dashboard" class="mt-6 inline-block text-blue-700 underline">
    {{ $t('pages.notFound.home') }}
  </RouterLink>
</template>
