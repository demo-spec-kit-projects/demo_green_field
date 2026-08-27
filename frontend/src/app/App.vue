<script setup lang="ts">
defineProps<{ title?: string }>()
</script>

<template>
  <main>
    <h1>{{ title ?? 'User Access Management' }}</h1>
    <RouterView />
  </main>
</template>
