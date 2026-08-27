<script setup lang="ts">
import { onMounted, ref } from 'vue'
import UserForm from './UserForm.vue'
import UserTable from './UserTable.vue'
import { listUsers, removeUser, updateUser, type User } from './users.api'

const tenantId = ref(new URLSearchParams(window.location.search).get('tenantId') ?? '')
const users = ref<User[]>([])
const nextCursor = ref<string | null>()
const error = ref('')

const load = async (cursor?: string) => {
  if (!tenantId.value) return
  error.value = ''
  try {
    const page = await listUsers(tenantId.value, cursor)
    users.value = cursor ? [...users.value, ...page.items] : page.items
    nextCursor.value = page.nextCursor ?? null
  } catch (cause) {
    error.value = cause instanceof Error ? cause.message : 'Unable to load users.'
  }
}

const update = async (user: User, displayName: string) => {
  try {
    const updated = await updateUser(tenantId.value, user, { displayName })
    users.value = users.value.map(item => item.id === updated.id ? updated : item)
  } catch (cause) {
    error.value = cause instanceof Error ? cause.message : 'Unable to update user.'
  }
}

const remove = async (user: User) => {
  try {
    await removeUser(tenantId.value, user)
    users.value = users.value.filter(item => item.id !== user.id)
  } catch (cause) {
    error.value = cause instanceof Error ? cause.message : 'Unable to remove user.'
  }
}

onMounted(() => load())
</script>

<template>
  <main>
    <h1>Users</h1>
    <p v-if="!tenantId">Select a tenant to manage users.</p>
    <template v-else>
      <UserForm :tenant-id="tenantId" @created="load()" />
      <p v-if="error" role="alert">{{ error }}</p>
      <UserTable :users="users" @update="update" @remove="remove" />
      <button v-if="nextCursor" type="button" @click="load(nextCursor ?? undefined)">Load more</button>
    </template>
  </main>
</template>
