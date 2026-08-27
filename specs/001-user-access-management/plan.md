# Implementation Plan: SaaS 使用者與權限管理後台

**Branch**: `001-user-access-management` | **Date**: 2026-08-27 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-user-access-management/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

建立一個可安全管理使用者生命週期、租戶關聯、平台/租戶角色與明確權限集合的管理後台。採 Vue 3 + TypeScript 前端、.NET 10 ASP.NET Core 模組化單體、PostgreSQL + EF Core、版本化 OpenAPI REST API；授權在伺服器端以 resource/action/scope 與明確 target-set 評估，關鍵變更與 audit outbox 在同一交易提交，並以獨立 append-only evidence store 保留可追溯證據。

## Technical Context

<!--
  ACTION REQUIRED: Replace the content in this section with the technical details
  for the project. The structure here is presented in advisory capacity to guide
  the iteration process.
-->

**Language/Version**: Vue 3 / TypeScript 5.x；C# / .NET 10 / ASP.NET Core

**Primary Dependencies**: Vue Router、Pinia（僅 session/UI 狀態）、OpenAPI client generation、ASP.NET Core、EF Core、OpenTelemetry、xUnit、FluentAssertions、Testcontainers、Playwright、Vitest、Vue Test Utils

**Storage**: PostgreSQL；EF Core relational model；transactional audit outbox；獨立 append-only/WORM-compatible audit evidence store

**Testing**: Vitest/Vue Test Utils、xUnit/FluentAssertions、ASP.NET WebApplicationFactory + Testcontainers、OpenAPI contract validation、Playwright、SAST/SCA/secret scan、OWASP ZAP

**Target Platform**: 瀏覽器管理後台；Linux container 上的 ASP.NET Core API；PostgreSQL

**Project Type**: Web application（Vue frontend + ASP.NET Core backend）

**Performance Goals**: 正常資料量下使用者/稽核查詢 p95 < 500 ms；高風險變更 API p95 < 1 s（不含外部 IdP）；稽核事件三條件組合查詢於 30 秒內完成任務

**Constraints**: default-deny；資料存取層與政策層雙重租戶隔離；管理帳號必須 MFA；高風險操作近期 re-auth、明確確認與理由；audit fail-closed；至少保留 90 天；v1 不含批次匯入/批次刪除；不可隱式角色繼承

**Scale/Scope**: v1 涵蓋使用者、租戶關聯、角色、權限、帳號狀態與稽核查詢/遮蔽匯出；單筆命令、伺服器端分頁；預留日後群組與政策擴充，不在本次實作

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

*Gate: PASS* - 使用者、租戶、角色、權限與稽核均以明確 domain/application 邊界設計，且 server-side policy 與 data-access scope 雙重執行。

*Gate: PASS* - 最小權限與職責分離透過平台/租戶角色分層、無隱式繼承、可授予集合檢查與最後管理者 invariant 落實。

*Gate: PASS* - 高風險操作使用既有 SSO/IdP、MFA/re-auth、canonical payload 綁定、冪等鍵與 optimistic concurrency；失敗時整體 rollback。

*Gate: PASS* - 結構化 audit event、交易內 outbox、append-only evidence、OpenTelemetry 與告警涵蓋可追溯性與事件應變。

*Gate: PASS* - unit、integration、contract、E2E 與 security tests 及 migration/rollback 驗證納入設計；核心授權測試要求 95% coverage 且所有負向案例通過。

*Gate: PASS* - 未引入 constitution 未授權的複雜度；採模組化單體而非 v1 微服務或 event sourcing，無需 complexity exception。

## Project Structure

### Documentation (this feature)

```text
specs/[###-feature]/
├── plan.md              # This file (/speckit-plan command output)
├── research.md          # Phase 0 output (/speckit-plan command)
├── data-model.md        # Phase 1 output (/speckit-plan command)
├── quickstart.md        # Phase 1 output (/speckit-plan command)
├── contracts/           # Phase 1 output (/speckit-plan command)
└── tasks.md             # Phase 2 output (/speckit-tasks command - NOT created by /speckit-plan)
```

### Source Code (repository root)
<!--
  ACTION REQUIRED: Replace the placeholder tree below with the concrete layout
  for this feature. Delete unused options and expand the chosen structure with
  real paths (e.g., apps/admin, packages/something). The delivered plan must
  not include Option labels.
-->

```text
backend/
├── src/
│   ├── Api/Users|Roles|Memberships|Audit/
│   ├── Application/Users|Roles|Memberships|Audit/
│   ├── Domain/Users|Authorization|Tenancy|Audit/
│   └── Infrastructure/Persistence|Identity|Audit|Observability/
└── tests/Unit|Integration|Contract/

frontend/
├── src/
│   ├── app/
│   ├── modules/users|roles|memberships|audit/
│   └── shared/api|auth|components|validation/
└── tests/unit|e2e/
```

**Structure Decision**: 採前後端分離的模組化單體。前端按 domain feature 組織並由 OpenAPI 產生型別；後端以 Api/Application/Domain/Infrastructure 分層，各管理流程在 Application use case 建立交易與授權邊界。租戶 scope、RBAC policy 與 audit domain 集中於可測試的 domain/application 元件，避免 controller 或 UI 成為安全規則唯一來源。

## Post-Design Constitution Check

*Gate: PASS* - 設計以 server-side policy、repository scope 與資料庫約束共同保護身份與租戶邊界；前端只作 UX 輔助。

*Gate: PASS* - permission tuple、角色分層、target-set、grantable scope 與最後管理者 invariant 使最小權限及職責分離可驗證。

*Gate: PASS* - 高風險 command 的 re-auth payload binding、IdempotencyRecord、If-Match 與 transaction rollback 覆蓋重放、競態及部分成功風險。

*Gate: PASS* - AuditEvent/outbox/evidence store、敏感資料白名單、查詢/匯出自我稽核與 OpenTelemetry 支援事件調查；保留至少 90 天由部署設定與 retention job 驗證。

*Gate: PASS* - OpenAPI contract、decision-table unit tests、真實 PostgreSQL integration tests、Playwright journeys、security scan 與 migration/rollback quickstart 已有對應產物。

## Implementation Phases

1. **Foundation**: 建立前後端骨架、OpenAPI 產碼、身份上下文、permission dictionary、錯誤碼、測試 fixtures、migration pipeline 與 audit schema。
2. **User lifecycle**: 實作伺服器端分頁、使用者 CRUD、狀態機、logical removal、concurrency 與基本 audit transaction。
3. **Tenant memberships**: 實作多租戶關聯、tenant-scoped roles、target-set、最後管理者 invariant 與隔離負向測試。
4. **RBAC governance**: 實作平台/租戶角色、明確 permission 集合、互斥/未知/超範圍驗證、授予撤銷與停用。
5. **High-risk controls**: 接入 IdP MFA/re-auth、canonical payload、確認/理由、冪等、重放保護與 fail-closed audit。
6. **Audit operations**: 實作條件查詢、cursor 分頁、遮蔽匯出、query/export self-audit、outbox relay 與 evidence integrity checks。
7. **Release hardening**: 完成效能、SAST/SCA/ZAP、migration upgrade、backup restore、rollback、監控 dashboard、告警與 runbook。

## Complexity Tracking

> **Fill ONLY if Constitution Check has violations that must be justified**

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| [e.g., Repository pattern] | [specific problem] | [why direct DB access insufficient] |
