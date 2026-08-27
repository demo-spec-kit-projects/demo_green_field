import { describe, expect, it } from 'vitest'
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'

describe('OpenAPI contract', () => {
  it('contains the management paths and security headers', () => {
    const contract = readFileSync(resolve(process.cwd(), '../specs/001-user-access-management/contracts/openapi.yaml'), 'utf8')
    expect(contract).toContain('/tenants/{tenantId}/users')
    expect(contract).toContain('Idempotency-Key')
    expect(contract).toContain('X-Reauth-Token')
    expect(contract).toContain('application/problem+json')
  })
})