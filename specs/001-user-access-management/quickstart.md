# Quickstart Validation Guide

本文件是實作完成後的端到端驗證入口；實際服務名稱與環境變數由 repository bootstrap 階段固定。

## Prerequisites

- .NET 10 SDK
- Node.js LTS、npm
- Docker（供 PostgreSQL、Testcontainers 與必要的 audit evidence 測試服務）
- 可測試的 SSO/IdP sandbox，含 MFA/re-auth stub

## Start

```powershell
# Backend
 dotnet restore backend
 dotnet ef database update --project backend/src --startup-project backend/src
 dotnet run --project backend/src

# Frontend
 cd frontend
 npm ci
 npm run dev
```

管理帳號必須來自 IdP sandbox，測試 fixture 需建立租戶 A/B、平台管理員、租戶 A/B 管理員與一般使用者。

## Automated checks

```powershell
# Frontend
cd frontend
npm run typecheck
npm run test:unit

# Backend
 dotnet test backend/tests/Unit
 dotnet test backend/tests/Integration
 dotnet test backend/tests/Contract

# End-to-end
npm --prefix frontend run test:e2e
```

## Required scenarios

1. 平台管理員新增使用者、建立租戶關聯、授予租戶角色；確認使用者清單與 audit event。
2. 租戶 A 管理員查詢、排序、cursor 分頁、修改租戶 A；嘗試 URL/query/body 指向租戶 B，全部拒絕且不洩漏存在性。
3. 僅有檢視權限的 principal 嘗試新增、刪除、授權，確認 server-side deny 與拒絕稽核。
4. 對高風險角色授予提交缺少 MFA、過期 challenge、重放 challenge、重複 idempotency key 與 stale version；確認沒有部分狀態。
5. 停用或撤銷最後一名租戶管理員；確認交易阻擋並要求替代管理者。
6. 以至少三個條件查詢 audit，確認必要欄位完整、敏感值遮蔽，且查詢/匯出本身被記錄。
7. 注入 audit outbox 寫入失敗與資料庫衝突；確認業務變更完整 rollback。
8. 連續重送相同管理命令；確認最多一次有效狀態變更與可判斷回應。

## Quality gates

- 授權、租戶隔離、狀態機、稽核核心 coverage >= 95%；其他 backend domain >= 85%；frontend feature logic >= 80%。
- 所有 allow/deny decision table 通過；未授權與跨租戶案例通過率 100%。
- 使用者與 audit query p95 < 500 ms；高風險 API p95 < 1 s（不含 IdP）。
- OpenAPI contract、SAST/SCA/secret scan 無未核准 high/critical 問題。
- Release 前完成 migration upgrade、backup restore、應用程式 rollback 與稽核完整性驗證。

API 路徑與錯誤格式詳見 [contracts/openapi.yaml](contracts/openapi.yaml)；資料欄位與 invariants 詳見 [data-model.md](data-model.md)。
