---

description: "Dependency-ordered implementation tasks for SaaS user access management"
---

# Tasks: SaaS 使用者與權限管理後台

**Input**: Design documents from `/specs/001-user-access-management/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md, `.specify/memory/constitution.md`

**Implementation rule**: 每個任務都必須完成其描述中的驗證方式與完成條件後才可勾選；高風險流程必須同時驗證 allow 與 deny 案例。

**Source layout**: Backend uses `backend/src/{Api,Application,Domain,Infrastructure}` and `backend/tests/{Unit,Integration,Contract}`; frontend uses `frontend/src/{app,modules,shared}` and `frontend/tests/{unit,e2e}`.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: 建立可建置、可測試、可產碼的前後端專案骨架。

- [ ] T001 建立 backend/.NET 10 solution、`backend/src` 與 `backend/tests` 專案分層，驗證：`dotnet build backend` 成功；完成條件：Api/Application/Domain/Infrastructure 與 Unit/Integration/Contract 專案可被 solution 載入。
- [ ] T002 [P] 建立 `frontend/package.json`、Vue 3 + TypeScript 應用骨架與 `frontend/src` feature module 目錄，驗證：`npm ci` 與 `npm run typecheck` 成功；完成條件：前端可啟動且 users/roles/memberships/audit 模組目錄存在。
- [ ] T003 [P] 設定 `backend/Directory.Build.props`、`backend/.editorconfig`、`frontend/.eslintrc` 與 formatter 設定，驗證：lint/format check 通過；完成條件：CI 使用固定版本的格式與靜態檢查規則。
- [ ] T004 [P] 建立 `backend/src/Api/openapi.yaml` 的版本化契約同步流程與 `frontend/src/shared/api/generated/` client 產碼設定，驗證：由 `specs/001-user-access-management/contracts/openapi.yaml` 產生型別且無 drift；完成條件：client request/response 型別可被前端編譯使用。
- [ ] T005 [P] 建立 `docker-compose.yml`、`.env.example` 與 `backend/src/Infrastructure/Configuration/` 設定 binding，驗證：PostgreSQL 與測試服務可由 quickstart 指令啟動；完成條件：秘密不進入 source control，所有必要設定有明確名稱與預設安全值。

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: 完成所有 user story 共用的身份、租戶隔離、交易、錯誤、資料與稽核基礎；本階段完成前不得開始故事實作。

- [ ] T006 建立 `backend/src/Domain/Tenancy/Tenant.cs`、`backend/src/Domain/Users/User.cs`、`backend/src/Domain/Memberships/TenantMembership.cs` 與 `backend/src/Domain/Roles/Role.cs` 基本 aggregate，驗證： domain unit tests 可建立所有合法狀態；完成條件：UUID、UTC timestamps、version、logical removal 與狀態列舉符合 `data-model.md`。
- [ ] T007 建立 `backend/src/Domain/Authorization/Permission.cs`、`RolePermission.cs`、`RoleAssignment.cs` 與 permission dictionary，驗證：未知/重複/wildcard/互斥 permission 的 decision table 全部拒絕；完成條件：permission tuple 僅接受 resource/action/scope 的明確組合且無隱式繼承。
- [ ] T008 [P] 建立 `backend/src/Domain/Audit/AuditEvent.cs`、`backend/src/Domain/Audit/IdempotencyRecord.cs` 與 `PendingHighRiskOperation.cs`，驗證：必要欄位與敏感欄位白名單 unit tests 通過；完成條件：事件可記錄 allowed/denied/failed、redacted before/after、hash reference 與一次性高風險 challenge。
- [ ] T009 建立 `backend/src/Infrastructure/Persistence/AppDbContext.cs`、entity configurations 與 `backend/src/Infrastructure/Persistence/Migrations/` 初始 migration，驗證： `dotnet ef database update`、唯一索引、外鍵與 optimistic concurrency；完成條件：TenantMembership unique pair、角色/權限 scope constraints 與 logical removal 欄位均落地。
- [ ] T010 建立 `backend/src/Infrastructure/Persistence/TenantScopeInterceptor.cs`、EF global filters 與 PostgreSQL RLS migration，驗證：租戶 A 查詢永遠無法讀取租戶 B；完成條件：repository scope 與 policy scope 雙重 default-deny，排序/分頁不能繞過隔離。
- [ ] T011 建立 `backend/src/Infrastructure/Identity/IdentityContext.cs`、OIDC claims mapping 與 MFA capability adapter，驗證：未登入、非管理帳號與無 MFA 管理帳號均拒絕管理 API；完成條件：actor、platform/tenant/system role、MFA 與 re-auth 狀態可供 application layer 使用。
- [ ] T012 建立 `backend/src/Application/Authorization/AuthorizationEvaluator.cs`、grantable scope evaluator 與 `backend/src/Api/Middleware/AuthorizationMiddleware.cs`，驗證： allow/deny decision table 涵蓋所有角色類型與跨租戶 target-set；完成條件：所有授予、撤銷、讀取與寫入均由 server-side policy 判斷，核心授權 coverage >= 95%。
- [ ] T013 建立 `backend/src/Application/Common/CommandTransaction.cs`、`backend/src/Application/Common/IdempotencyService.cs` 與 `backend/src/Application/Common/ConcurrencyService.cs`，驗證：相同 key 重送只回傳相同結果、不同 payload 回 conflict、stale version 被拒絕；完成條件：idempotency record、狀態變更與 rollback 在同一交易邊界。
- [ ] T014 建立 `backend/src/Application/Audit/AuditWriter.cs` 與 `backend/src/Infrastructure/Audit/AuditOutboxRepository.cs`，驗證：成功變更產生一筆 audit event/outbox、deny 只產生拒絕事件、audit 寫入失敗會 rollback；完成條件：所有 state-changing command 都能 fail-closed 並保留 redacted evidence。
- [ ] T015 建立 `backend/src/Api/ProblemDetails/ProblemDetailsMiddleware.cs` 與錯誤碼目錄 `backend/src/Application/Common/ErrorCodes.cs`，驗證： 401/403/404/409/422 schema 符合 OpenAPI 且不洩漏未授權資源存在性；完成條件：前端可依 code 顯示可修正訊息，traceId 可追蹤。
- [ ] T016 [P] 建立 `backend/tests/Unit/Fixtures/AuthorizationFixture.cs`、`backend/tests/Integration/Fixtures/TestDatabaseFixture.cs`、`frontend/tests/fixtures/` 與 IdP/MFA sandbox stub，驗證：測試可建立租戶 A/B、三類管理員與一般使用者；完成條件：所有後續 story 可重用一致 fixture，且 PostgreSQL 使用 Testcontainers。
- [ ] T017 [P] 建立 `frontend/src/app/router.ts`、`frontend/src/app/main.ts`、`frontend/src/shared/auth/`、`frontend/src/shared/components/` 與 query/cache client，驗證：未授權頁面與 loading/error 狀態可用；完成條件：前端只作 UX gating，API server response 才是信任邊界。
- [ ] T018 建立 `backend/tests/Contract/OpenApiContractTests.cs` 與 `frontend/tests/unit/api-contract.spec.ts`，驗證：實作 endpoint/schema/status/error response 與 `contracts/openapi.yaml` 一致；完成條件：contract check 可在 CI 中阻擋 breaking drift。

**Checkpoint**: `dotnet build backend`、`npm run typecheck`、初始 migration、授權 deny、tenant isolation、audit rollback 與 OpenAPI contract checks 全部通過。

## Phase 3: User Story 1 - 管理租戶使用者生命週期 (Priority: P1) - MVP

**Goal**: 管理員可在授權租戶中以 server-side cursor 分頁搜尋、檢視、新增、編輯、停用、啟用與 logical removal 使用者。

**Independent Test**: 建立租戶 A/B 與管理員，完成租戶 A 使用者新增、更新、停用、啟用；確認重複資料、越權、跨租戶與非法狀態轉換均拒絕且有 audit。

- [ ] T019 [P] [US1] 建立 `backend/tests/Unit/Users/UserStateMachineTests.cs` 與 `backend/tests/Unit/Users/UserValidationTests.cs`，驗證：合法狀態轉換、removed terminal、大小寫等價唯一性與必要欄位；完成條件：所有允許與拒絕轉換及格式邊界測試通過。
- [ ] T020 [P] [US1] 建立 `backend/tests/Contract/Users/UserContractTests.cs`，驗證： `GET/POST /api/v1/tenants/{tenantId}/users` 與 `GET/PATCH/DELETE .../{userId}` 的 request/response/status；完成條件：cursor、If-Match、Idempotency-Key 與 ProblemDetails 均符合契約。
- [ ] T021 [P] [US1] 建立 `backend/src/Application/Users/UserLifecycleService.cs` 與 `backend/src/Application/Users/UserCommands.cs`，驗證： command 先做 scope/auth、validation、concurrency、mutation、audit transaction；完成條件：新增/編輯/停用/啟用/移除均有清楚錯誤碼與 fail-closed audit。
- [ ] T022 [P] [US1] 建立 `backend/src/Api/Users/UserEndpoints.cs` 與 `backend/src/Api/Users/UserDtos.cs`，驗證： API 僅回傳授權資料、跨租戶回 403 或不可見 404、清單固定 `createdAt,id` cursor 排序；完成條件：端點完整實作 OpenAPI Users paths 且不支援批次操作。
- [ ] T023 [US1] 建立 `backend/tests/Integration/Users/UserLifecycleTests.cs`，驗證：使用者完整 CRUD/state journey、重試冪等、stale If-Match、audit before/after 與 rollback；完成條件：獨立測試通過且沒有重複 user 或 audit mutation。
- [ ] T024 [P] [US1] 建立 `frontend/src/modules/users/UsersPage.vue`、`UserForm.vue`、`UserTable.vue` 與 `frontend/src/modules/users/users.api.ts`，驗證：搜尋、狀態篩選、cursor 分頁、表單驗證與 API 錯誤呈現；完成條件：管理員不離開流程即可新增、編輯、停用、啟用與移除，UI 不繞過 server policy。
- [ ] T025 [US1] 建立 `frontend/tests/e2e/user-lifecycle.spec.ts`，驗證：管理後台新增、更新、停用、啟用流程與 tenant B 越權案例；完成條件：Playwright journey 通過，且拒絕訊息不洩漏 B 的使用者資料。

**Checkpoint**: US1 的 API、前端與整合/E2E 驗證可獨立執行，並符合 SC-001、SC-004 的使用者生命週期部分。

## Phase 4: User Story 2 - 管理角色與權限政策 (Priority: P1)

**Goal**: 管理者可建立、檢視、編輯、停用與移除具明確 scope 的 platform/tenant/system role，並安全授予與撤銷。

**Independent Test**: 建立只讀角色並授予測試使用者，確認讀取允許、新增/刪除/跨租戶拒絕；撤銷後權限立即失效；空白、互斥、未知、超範圍權限均拒絕。

- [ ] T026 [P] [US2] 建立 `backend/tests/Unit/Roles/RolePermissionPolicyTests.cs` 與 `backend/tests/Unit/Authorization/GrantableScopeTests.cs`，驗證： explicit permission、無 hierarchy、互斥/未知/重複/超範圍與角色類型邊界；完成條件：allow/deny decision table 全通過且核心 coverage >= 95%。
- [ ] T027 [P] [US2] 建立 `backend/tests/Contract/Roles/RoleContractTests.cs`，驗證： tenant roles GET/POST 及角色治理 response/error schema；完成條件：permissionKeys、roleType、reason、Idempotency-Key 與 re-auth header 均有契約測試。
- [ ] T028 [US2] 建立 `backend/src/Application/Roles/RoleGovernanceService.cs`、`RoleAssignmentService.cs` 與 permission validator，驗證：建立/編輯/停用/移除/授予/撤銷均重新計算 server-side authorization；完成條件：disabled/removed role 不可新授予，無效 assignment 不會部分提交。
- [ ] T029 [US2] 建立 `backend/src/Api/Roles/RoleEndpoints.cs` 與 `backend/src/Api/Roles/RoleDtos.cs`，驗證：未授權 actor 看不到角色存在性、租戶角色只能在 scope 內操作、刪除使用中角色會要求替代授權；完成條件：實作契約所需 role endpoints 並回傳一致 ProblemDetails。
- [ ] T030 [US2] 建立 `backend/tests/Integration/Roles/RoleGovernanceTests.cs`，驗證：只讀角色 allow/deny、跨租戶阻擋、撤銷即時失效、角色停用與 audit；完成條件：角色與權限政策可獨立測試且不依賴前端。
- [ ] T031 [P] [US2] 建立 `frontend/src/modules/roles/RolesPage.vue`、`RoleForm.vue`、`PermissionPicker.vue` 與 `frontend/src/modules/roles/roles.api.ts`，驗證： permission dictionary、scope、衝突提示、確認與理由輸入；完成條件：UI 清楚呈現影響範圍，但所有治理規則由 API 最終裁決。
- [ ] T032 [US2] 建立 `frontend/tests/e2e/role-governance.spec.ts`，驗證：建立只讀角色、授予/撤銷、非法 permission 與使用中角色停用流程；完成條件：允許與拒絕操作的畫面、API 結果及 audit 可觀察。

## Phase 5: User Story 5 - 安全處理高風險管理操作 (Priority: P1)

**Goal**: 對角色/權限變更、租戶關聯與帳號狀態轉換套用近期 re-auth、MFA、canonical payload、明確確認、理由、冪等與一次性 replay protection。

**Independent Test**: 以不同管理角色測試成功、MFA/re-auth 缺失、過期、重放、權限不足、stale version、重複提交；確認無部分狀態且每一結果可稽核。

- [ ] T033 [P] [US5] 建立 `backend/tests/Unit/HighRisk/ReauthPayloadTests.cs`、`IdempotencyTests.cs` 與 `ReplayProtectionTests.cs`，驗證： canonical payload hash 綁定 actor/target/scope/version、TTL、usedAt 與 request hash；完成條件：篡改、過期、重放及同 key 不同 payload 全部拒絕。
- [ ] T034 [US5] 建立 `backend/src/Application/HighRisk/ReauthService.cs`、`PendingOperationService.cs` 與 `HighRiskCommandPipeline.cs`，驗證：最終 commit 再次執行 authorization、concurrency、last-admin invariant 與 audit；完成條件：缺少 MFA/re-auth、過期或失敗時整體 rollback。
- [ ] T035 [US5] 整合 `backend/src/Api/Middleware/ReauthMiddleware.cs`、`backend/src/Api/Filters/IdempotencyFilter.cs` 與 high-risk endpoint metadata，驗證：所有政策指定端點強制 headers/confirmation/reason；完成條件：前端無法藉由省略欄位或竄改 body 繞過控制。
- [ ] T036 [US5] 建立 `backend/tests/Integration/HighRisk/HighRiskCommandTests.cs`，驗證：角色授予、權限變更、membership、status transition 的成功/拒絕/重試/衝突案例；完成條件：每個案例均驗證 business state、idempotency response 與 audit event。
- [ ] T037 [P] [US5] 建立 `frontend/src/shared/auth/ReauthDialog.vue`、`frontend/src/shared/components/ConfirmationReasonForm.vue` 與 high-risk command adapter，驗證：影響範圍、確認文字、理由、過期與錯誤狀態可操作；完成條件：所有高風險 UI 流程不可在未完成驗證前送出 mutation。
- [ ] T038 [US5] 建立 `frontend/tests/e2e/high-risk-operations.spec.ts`，驗證：缺 MFA、過期 challenge、重放 challenge、重複 Idempotency-Key 與 stale version；完成條件：Playwright 證明沒有部分授權狀態，且結果可由 audit 查回。

## Phase 6: User Story 3 - 維護租戶關聯與帳號狀態 (Priority: P2)

**Goal**: 平台/系統管理員可管理多租戶 membership、每租戶角色與狀態；租戶管理員只能管理自身租戶，並保護最後關鍵管理者。

**Independent Test**: 同一使用者加入租戶 A/B 並授予不同角色，移除其中一個 membership；確認各租戶可見資料、可用操作與最後管理者 invariant 正確。

- [ ] T039 [P] [US3] 建立 `backend/tests/Unit/Memberships/MembershipInvariantTests.cs`，驗證： active tenant 才能新增、validity window、user/tenant/membership 狀態、unique pair 與最後 MFA-capable critical admin invariant；完成條件：最後管理者停用、移除或撤權的所有負向案例通過。
- [ ] T040 [P] [US3] 建立 `backend/tests/Contract/Memberships/MembershipContractTests.cs`，驗證： `POST /api/v1/tenants/{tenantId}/memberships` 的 scope、reason、roleIds、reauth/idempotency 與錯誤回應；完成條件：契約檢查涵蓋跨租戶與衝突回應。
- [ ] T041 [US3] 建立 `backend/src/Application/Memberships/MembershipService.cs`、`LastAdminInvariantService.cs` 與 membership commands，驗證：建立/更新/移除/角色調整皆在交易鎖定下檢查替代管理者；完成條件：membership 狀態與角色明確保存，使用者重新啟用不恢復已撤銷 assignment。
- [ ] T042 [US3] 建立 `backend/src/Api/Memberships/MembershipEndpoints.cs` 與 DTO mapping，驗證： tenant admin 無法讀寫 tenant B、平台 cross-tenant 操作必須 target-set 且每租戶重新授權；完成條件：所有 membership path 均套用 US5 high-risk pipeline。
- [ ] T043 [US3] 建立 `backend/tests/Integration/Memberships/MembershipIsolationTests.cs`，驗證： A/B 多租戶資料隔離、不同角色效果、移除 membership、最後管理者阻擋與 audit；完成條件：測試不依賴 UI 且在真實 PostgreSQL transaction 下通過。
- [ ] T044 [P] [US3] 建立 `frontend/src/modules/memberships/MembershipPanel.vue`、`MembershipForm.vue` 與 `memberships.api.ts`，驗證：多租戶明確 scope、角色與 validity、替代管理者提示；完成條件：管理員可在同一使用者流程管理 membership，且不顯示未授權租戶。
- [ ] T045 [US3] 建立 `frontend/tests/e2e/membership-isolation.spec.ts`，驗證：使用者在 A/B 的不同角色、移除 B 關聯與最後管理者錯誤流程；完成條件：UI 與 server response 均符合隔離及 invariant。

## Phase 7: User Story 4 - 查詢與追溯審計日誌 (Priority: P2)

**Goal**: 授權管理者依多條件查詢、cursor 分頁、檢視與遮蔽匯出 audit evidence，且查詢/匯出本身也被稽核。

**Independent Test**: 建立成功角色變更與拒絕跨租戶操作，以至少三條件查到兩筆事件；租戶管理員只能看到自身租戶且敏感值被遮蔽。

- [ ] T046 [P] [US4] 建立 `backend/tests/Unit/Audit/AuditRedactionTests.cs`、`AuditScopeTests.cs` 與 `AuditQueryTests.cs`，驗證：敏感欄位遮蔽、tenant scope、時間/actor/action/decision 組合與固定 cursor 排序；完成條件：密碼、token、credential、secret 與不必要個資永不輸出。
- [ ] T047 [P] [US4] 建立 `backend/tests/Contract/Audit/AuditContractTests.cs`，驗證： `/audit-events` query filters、page schema、export request、reauth/idempotency 與錯誤格式；完成條件：空條件、跨租戶與 export contract 均明確符合 OpenAPI。
- [ ] T048 [US4] 建立 `backend/src/Application/Audit/AuditQueryService.cs`、`AuditRedactor.cs` 與 `AuditExportService.cs`，驗證： query/export 先做授權 scope 再套用資料過濾，並各自產生 self-audit event；完成條件：查詢不可藉由 filter/sort/page 越權，export 使用非敏感欄位白名單。
- [ ] T049 [US4] 建立 `backend/src/Api/Audit/AuditEndpoints.cs` 與 `AuditExportJob.cs`，驗證： query cursor、三條件組合、跨租戶 target set、202 export 與不可見資源錯誤；完成條件：API response 與 contracts 完全一致且支援至少 90 天保留範圍。
- [ ] T050 [US4] 建立 `backend/src/Infrastructure/Audit/AuditRelay.cs`、`EvidenceStoreClient.cs`、hash-chain checkpoint 與 `RetentionJob.cs`，驗證： outbox relay、append-only evidence integrity、90 天 retention 與 logical removal reference；完成條件：relay 重試不重複事件，完整性檢查可偵測 hash/sequence 異常。
- [ ] T051 [US4] 建立 `backend/tests/Integration/Audit/AuditQueryAndEvidenceTests.cs`，驗證：成功/拒絕事件、query/export self-audit、redaction、relay failure rollback、hash chain 與 retention；完成條件：所有必要欄位可追溯且 audit failure 使高風險變更 fail-closed。
- [ ] T052 [P] [US4] 建立 `frontend/src/modules/audit/AuditPage.vue`、`AuditFilters.vue`、`AuditTable.vue`、`AuditExportDialog.vue` 與 `audit.api.ts`，驗證：多條件查詢、cursor、遮蔽欄位、權限錯誤與 export confirmation；完成條件：管理者可在 30 秒內完成指定事件查詢流程，且不顯示越權資料。
- [ ] T053 [US4] 建立 `frontend/tests/e2e/audit-traceability.spec.ts`，驗證：成功與拒絕事件查詢、至少三條件篩選、租戶隔離、敏感值遮蔽與 export self-audit；完成條件：E2E 證明事件可重建 actor/time/action/target/scope/result。

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: 完成 release hardening、效能、安全、可觀測性、migration/rollback 與完整 quickstart 驗證。

- [ ] T054 [P] 建立 `backend/src/Infrastructure/Observability/Telemetry.cs`、dashboard 設定 `ops/dashboards/user-access.json` 與 alerts `ops/alerts/user-access.yaml`，驗證： traceId/correlationId、拒絕率、audit relay failure 與高風險 latency 可觀測；完成條件：SC-003/SC-004 相關事件有可告警指標與 runbook link。
- [ ] T055 [P] 建立 `backend/tests/Performance/UserAndAuditQueryBenchmarks.cs`，驗證：正常資料量 users/audit query p95 < 500ms、高風險 API p95 < 1s（不含 IdP）；完成條件：固定 fixture、結果與查詢計畫附在效能報告，不以移除隔離條件換取速度。
- [ ] T056 [P] 建立 `backend/tests/Security/AuthorizationSecurityTests.cs` 與 `frontend/tests/security/secret-scan-baseline.json`，驗證：執行 SAST、SCA、secret scan 與 OWASP ZAP；完成條件：無未核准 high/critical 問題，且跨租戶/privilege escalation 負向案例 100% 通過。
- [ ] T057 [P] 建立 `backend/tests/Integration/Migrations/MigrationUpgradeRollbackTests.cs` 與 `ops/runbooks/migration-rollback.md`，驗證： expand-migrate-contract、upgrade、backup restore、application rollback 與既有 audit reference；完成條件：rollback 不破壞保留期間內 evidence，也不留下半套授權 schema。
- [ ] T058 [P] 更新 `specs/001-user-access-management/quickstart.md` 與 `docs/user-access-management-operations.md`，驗證：新環境可依文件啟動並完成八個 required scenarios；完成條件：命令、服務名稱、環境變數、測試帳號與故障排除步驟皆與實作一致。
- [ ] T059 執行 `frontend/npm run typecheck`、`frontend/npm run test:unit`、`dotnet test backend/tests/Unit`、`dotnet test backend/tests/Integration`、`dotnet test backend/tests/Contract` 與 `npm --prefix frontend run test:e2e`，驗證：全套測試與 coverage gates；完成條件：所有 allow/deny 案例通過、核心 coverage >= 95%、frontend feature logic >= 80%。
- [ ] T060 執行 `quickstart.md` 全流程與 release checklist `ops/release/user-access-management.md`，驗證： SC-001 至 SC-007、90 天稽核、隔離、回歸與可追溯性；完成條件：release owner 取得建置、測試、效能、安全、migration/restore/rollback 與監控證據。

## Dependencies & Execution Order

### Phase Dependencies

- Phase 1 has no feature dependencies; T001-T005 may run in parallel where files do not overlap.
- Phase 2 depends on Phase 1; T006-T018 establish the blocking database, identity, authorization, transaction, audit, frontend shell and contract infrastructure.
- Phase 3 (US1), Phase 4 (US2) and Phase 5 (US5) depend on Phase 2. US5 is a shared high-risk pipeline and must be complete before US3 membership mutations; US2 role assignment also consumes US5.
- Phase 6 (US3) depends on US2 role definitions and US5 high-risk controls, in addition to Phase 2.
- Phase 7 (US4) depends on audit foundations in Phase 2 and emits evidence for all completed stories; it can begin after those foundations, but final traceability validation waits for US1-US5 events.
- Phase 8 depends on all required user stories and is the release gate.

### User Story Completion Order

`Phase 1 -> Phase 2 -> US1 (P1 MVP) -> US2 (P1) -> US5 (P1 shared control) -> US3 (P2) -> US4 (P2) -> Polish`

US1 and the initial US2 domain work may be staffed in parallel after Phase 2, but US2 assignment flows and US3 mutations require US5. US4 query UI may proceed in parallel with story implementation after the audit foundation, while its end-to-end traceability check waits for real events.

### Within Each Story

Tests/contract checks are created before implementation and must initially fail or expose the missing behavior. Implement domain policy before application services, services before API endpoints, and backend behavior before frontend integration. Every story checkpoint must pass independently before its dependent story is started.

## Parallel Execution Examples

### After Phase 2

- Developer A: T019-T025 (US1 user lifecycle)
- Developer B: T026-T032 (US2 role policy, excluding assignment paths that need US5)
- Developer C: T046-T052 (US4 audit query/read UI)

### After US5 foundation tasks

- Developer A: T039-T045 (US3 memberships)
- Developer B: T033-T038 (US5 high-risk controls and E2E)
- Developer C: T051-T053 (US4 evidence integration and E2E, after events exist)

### Within a story

- Unit and contract tests marked `[P]` can run in parallel with each other before implementation.
- Backend domain/application tasks and frontend component tasks can run in parallel once their API types/contracts are fixed.
- Integration/E2E tasks begin only after the implementation tasks they exercise are complete.

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US1, including server-side pagination, lifecycle state machine, authorization, audit and E2E validation.
3. Stop at the US1 checkpoint and validate the independent test; this is the smallest demonstrable MVP.

### Incremental Delivery

1. Add US2 role and permission governance, then validate read-only allow/deny and revocation.
2. Add US5 high-risk controls before exposing role assignment, membership mutation or sensitive status changes.
3. Add US3 multi-tenant memberships and last-admin invariant.
4. Add US4 audit query/export/evidence operations.
5. Apply Phase 8 release hardening and run the complete quickstart checklist.

## Completion Criteria

- [ ] All 60 tasks are completed in dependency order, with no dependent task started before its prerequisite checkpoint.
- [ ] Every task line follows `- [ ] T### [P?] [US?] Description with file path`; setup/foundational/polish tasks have no story label, and story tasks have exactly one story label.
- [ ] Every task specifies an executable verification method and an observable completion condition.
- [ ] US1, US2, US3, US4 and US5 each pass their independent test criteria, including negative authorization and tenant-isolation cases.
- [ ] MVP scope is deployable after Phase 3; later phases preserve earlier story behavior.
