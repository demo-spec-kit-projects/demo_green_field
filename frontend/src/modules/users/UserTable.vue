<script setup lang="ts">
import type { User } from './users.api'

defineProps<{ users: User[] }>()
const emit = defineEmits<{ update: [user: User, displayName: string]; remove: [user: User] }>()
</script>

<template>
  <table>
    <thead><tr><th>Name</th><th>Email</th><th>Status</th><th>Actions</th></tr></thead>
    <tbody>
      <tr v-for="user in users" :key="user.id">
        <td><input :value="user.displayName" @change="emit('update', user, ($event.target as HTMLInputElement).value)" /></td>
        <td>{{ user.email }}</td>
        <td>{{ user.status }}</td>
        <td><button v-if="user.status !== 'removed'" type="button" @click="emit('remove', user)">Remove</button></td>
      </tr>
    </tbody>
  </table>
</template>
