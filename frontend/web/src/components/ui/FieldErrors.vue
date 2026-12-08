<script setup lang="ts">
/** A field's error list, with an icon so the error isn't shown by colour alone (WCAG 1.4.1). */
defineProps<{ id: string; errors: string[] }>()
</script>

<template>
  <ul v-if="errors.length" :id="id" class="flex flex-col gap-0.5 text-sm font-medium text-danger">
    <li v-for="error in errors" :key="error" class="flex items-start gap-1.5">
      <svg viewBox="0 0 20 20" fill="currentColor" class="mt-0.5 size-4 shrink-0" aria-hidden="true">
        <path
          fill-rule="evenodd"
          d="M18 10a8 8 0 1 1-16 0 8 8 0 0 1 16 0Zm-8-5a.75.75 0 0 1 .75.75v4.5a.75.75 0 0 1-1.5 0v-4.5A.75.75 0 0 1 10 5Zm0 10a1 1 0 1 0 0-2 1 1 0 0 0 0 2Z"
          clip-rule="evenodd"
        />
      </svg>
      <span>{{ error }}</span>
    </li>
  </ul>
</template>
