export type UserStatus = 'invited' | 'active' | 'suspended' | 'locked' | 'removed'

export interface User {
  id: string
  externalSubject: string
  email: string
  displayName: string
  status: UserStatus
  version: string
}

export interface UserPage {
  items: User[]
  nextCursor?: string | null
}

const request = async <T>(url: string, init?: RequestInit): Promise<T> => {
  const response = await fetch(url, { headers: { 'Content-Type': 'application/json', ...init?.headers }, ...init })
  if (!response.ok) throw new Error((await response.json().catch(() => null))?.detail ?? `Request failed (${response.status})`)
  return response.status === 204 ? (undefined as T) : response.json()
}

const base = (tenantId: string) => `/api/v1/tenants/${tenantId}/users`
const key = () => crypto.randomUUID().replaceAll('-', '')

export const listUsers = (tenantId: string, cursor?: string) => request<UserPage>(`${base(tenantId)}?pageSize=25${cursor ? `&cursor=${encodeURIComponent(cursor)}` : ''}`)
export const createUser = (tenantId: string, input: Pick<User, 'externalSubject' | 'email' | 'displayName'>) => request<User>(base(tenantId), { method: 'POST', headers: { 'Idempotency-Key': key() }, body: JSON.stringify(input) })
export const updateUser = (tenantId: string, user: User, patch: { displayName?: string; status?: UserStatus }) => request<User>(`${base(tenantId)}/${user.id}`, { method: 'PATCH', headers: { 'Idempotency-Key': key(), 'If-Match': user.version }, body: JSON.stringify(patch) })
export const removeUser = (tenantId: string, user: User) => request<void>(`${base(tenantId)}/${user.id}`, { method: 'DELETE', headers: { 'Idempotency-Key': key(), 'If-Match': user.version } })
