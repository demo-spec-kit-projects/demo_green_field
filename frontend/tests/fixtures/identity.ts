export const tenantA = '00000000-0000-0000-0000-000000000001'
export const tenantB = '00000000-0000-0000-0000-000000000002'

export const adminIdentity = {
  authenticated: true,
  role: 'tenant_admin',
  mfa: true,
  tenantIds: [tenantA]
}

export const regularIdentity = {
  authenticated: true,
  role: 'regular_user',
  mfa: false,
  tenantIds: [tenantA]
}