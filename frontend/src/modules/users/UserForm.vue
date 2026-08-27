<script setup lang="ts">
import { reactive, ref } from 'vue'
import { createUser } from './users.api'

const props = defineProps<{ tenantId: string }>()
const emit = defineEmits<{ created: [] }>()
const error = ref('')
const form = reactive({ externalSubject: '', email: '', displayName: '' })

const submit = async () => {
  error.value = ''
  try {
    await createUser(props.tenantId, form)
    form.externalSubject = ''
    form.email = ''
    form.displayName = ''
    emit('created')
  } catch (cause) {
    error.value = cause instanceof Error ? cause.message : 'Unable to create user.'
  }
}
</script>

<template>
  <form @submit.prevent="submit">
    <input v-model="form.externalSubject" required placeholder="External subject" />
    <input v-model="form.email" required type="email" placeholder="Email" />
    <input v-model="form.displayName" required placeholder="Display name" />
    <button type="submit">Add user</button>
    <p v-if="error" role="alert">{{ error }}</p>
  </form>
</template>
