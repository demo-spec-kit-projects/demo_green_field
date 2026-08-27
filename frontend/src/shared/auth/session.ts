import { reactive } from 'vue'

export const session = reactive({
  authenticated: false,
  loading: false,
  error: null as string | null
})
