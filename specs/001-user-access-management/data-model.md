# Data Model

## Tenant

- `id`: UUID, immutable primary key
- `name`: required, normalized, unique among active tenants
- `status`: `active | suspended | closed`
- `createdAt`, `updatedAt`: UTC timestamps
- `version`: optimistic concurrency token

Only `active` tenants can receive new memberships. A closed tenant is retained as a historical reference.

## User

- `id`: UUID, immutable identity reference from SSO/IdP
- `externalSubject`: required, unique per IdP
- `email`: normalized identifier, unique per identity source
- `displayName`: required, non-sensitive editable profile data
- `status`: `invited | active | suspended | locked | removed`
- `createdAt`, `updatedAt`, `removedAt`: UTC timestamps
- `version`: optimistic concurrency token

Permitted transitions are `invited -> active`, `active -> suspended|locked|removed`, `suspended -> active|removed`, `locked -> active|removed`; `removed` is terminal for v1. Reactivation never restores revoked memberships or roles.

## TenantMembership

- `id`: UUID
- `userId`, `tenantId`: required foreign keys; unique pair
- `status`: `active | suspended | removed`
- `roles`: explicit membership role assignments
- `validFrom`, `validTo`: optional UTC validity window
- `createdAt`, `updatedAt`, `removedAt`, `version`

A membership is usable only when user, tenant and membership are active and the validity window is open. A tenant must retain at least one active, MFA-capable management principal with a critical management permission.

## Role

- `id`: UUID
- `name`: normalized unique name within `roleType` and scope
- `roleType`: `platform | tenant | system`
- `tenantId`: nullable for platform/system roles; required for tenant-owned roles
- `status`: `active | disabled | removed`
- `description`, `createdBy`, `createdAt`, `updatedAt`, `version`
- `permissions`: explicit RolePermission records

Roles have no hierarchy or implicit inheritance. Disabled/removed roles cannot be newly assigned. Existing assignments must be safely replaced before disabling a role that would leave an invalid authorization state.

## Permission

- `id`: UUID
- `resource`: controlled dictionary value
- `action`: controlled dictionary value
- `scopeType`: `platform | tenant | resource`
- `scopeValue`: platform marker, tenant UUID, or resource UUID
- `key`: canonical unique tuple
- `conflictGroup`: optional mutual-exclusion group

Unknown, duplicate, wildcard, mutually exclusive, or out-of-grantable-range permissions are rejected. Effective permissions are computed server-side from explicit role assignments and current scope.

## RoleAssignment

- `id`: UUID
- `principalId`: user or service principal
- `roleId`: required foreign key
- `tenantId`: nullable for platform assignment; required for tenant assignment
- `grantedBy`, `grantReason`, `createdAt`, `revokedAt`, `version`

The assignment scope must be contained by the granting actor's grantable scope. Grant and revoke are high-risk commands.

## AuditEvent

Append-only logical event and evidence reference:

- `eventId`: UUID, globally unique
- `sequence`: monotonic per evidence stream
- `actorId` or `serviceIdentity`: required
- `occurredAt`: UTC timestamp
- `source`, `correlationId`, `requestId`
- `action`, `resource`, `targetReference`
- `tenantScope`: explicit tenant set or platform scope
- `decision`: `allowed | denied | failed`
- `reasonCode`, `reasonDetail`: refusal context where applicable
- `before`, `after`: redacted minimal JSON diff
- `previousHash`, `eventHash`, `checkpointReference`

No password, token, credential, secret or unnecessary personal data is stored. Audit query/export is itself audited. Records remain readable after logical removal of referenced entities.

## IdempotencyRecord

- `key`, `actorId`, `operationName`, `requestHash`: unique operation identity
- `status`: `in_progress | completed | failed`
- `responseReference`, `createdAt`, `expiresAt`

A reused key with a different request hash returns conflict. The record and command mutation share a transaction where possible.

## PendingHighRiskOperation

- `id`, `actorId`, `operationName`, `canonicalPayloadHash`
- `tenantScope`, `targetReference`, `expectedVersion`
- `reauthChallengeReference`, `expiresAt`, `usedAt`
- `confirmationText`, `reason`

The server recomputes the hash and rechecks authorization, concurrency and invariants at final commit. Expired or used challenges cannot be replayed.

## Relationships and invariants

- Tenant 1..n TenantMembership; User 1..n TenantMembership.
- Role n..n Permission through RolePermission.
- TenantMembership/Principal n..n Role through RoleAssignment.
- Every state-changing command emits exactly one logical audit event and one outbox record on successful transaction; denied requests emit a denied event without mutating business state.
- Tenant scope is mandatory for tenant-owned reads and writes; cross-tenant scope requires explicit platform permission and target set.
- The last qualified tenant administrator cannot be disabled, removed, or stripped of critical permissions without a controlled replacement/break-glass workflow.
