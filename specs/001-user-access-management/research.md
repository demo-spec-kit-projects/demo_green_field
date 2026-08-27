# Research: SaaS 使用者與權限管理後台

## Decision: 採 Vue 3 + TypeScript feature modules

**Rationale:** 以 users、roles、memberships、audit 對齊業務邊界；Pinia 僅保存 session/UI 狀態，伺服器資料使用 query/cache；OpenAPI 產生 client 型別，避免 DTO 漂移。前端權限只控制顯示與操作體驗，不能作為信任邊界。

**Alternatives considered:** 技術類型分層會讓單一功能散落；微前端與目前規模不匹配；以 Pinia 管理所有資料會增加過期快取與競態。

## Decision: 採 .NET 10 ASP.NET Core 模組化單體

**Rationale:** Api/Application/Domain/Infrastructure 分層可集中授權、交易與狀態規則並維持可測試性；共享交易與 PostgreSQL 一致性適合 v1。日後可在不改公開契約下抽離 audit relay。

**Alternatives considered:** 傳統三層容易把政策塞入 controller/service；微服務會增加跨服務交易與稽核一致性成本；event sourcing 超出目前需求。

## Decision: PostgreSQL + EF Core，交易內 audit outbox

**Rationale:** 關聯、唯一索引、外鍵、條件更新與最後管理者檢查需要 relational transaction。每個管理命令依序執行 idempotency、server-side authorization、domain invariant、變更與 audit outbox，全部同一交易提交；失敗則 rollback。使用者與角色採 logical removal/tombstone，保留歷史參照。

**Alternatives considered:** 非同步 audit 會有主資料成功但稽核遺失的窗口；NoSQL 不利於關聯一致性；每租戶獨立資料庫的 migration/營運成本過高。

## Decision: 明確 RBAC tuple 與 target-set

**Rationale:** permission 由 `resource/action/scope` 表示；平台角色與租戶角色分離，禁止隱式繼承、wildcard、未知/重複/互斥權限。跨租戶操作必須有明確平台級權限、非空 target tenant set、理由與每租戶 server-side 檢查。每次授予權限都不得超過操作者可授予集合。

**Alternatives considered:** 角色階層會造成不透明 privilege escalation；只用 JWT claims 無法即時反映撤權；只用 ABAC/policy engine 會提高 v1 驗證與解釋成本。

## Decision: 多層租戶隔離

**Rationale:** API/Application 解析並驗證 scope，repository 強制帶 scope，EF global filter 作預設保護，PostgreSQL RLS 作可評估的額外防線。列表、排序、分頁、匯出與 audit query 共用同一授權範圍，避免旁路。

**Alternatives considered:** 只在 controller 或只靠 RLS 都不足以表達完整平台政策與高風險流程；手寫每次 filter 容易遺漏。

## Decision: 高風險操作使用 re-auth、canonical payload、冪等與樂觀鎖

**Rationale:** 既有 SSO/IdP 提供身份來源，管理帳號必須 MFA；授予/撤權、租戶關聯、狀態轉換與跨租戶操作建立 server-side pending operation，將 payload hash 綁定操作者、租戶、目標與版本，短期一次性使用。最終提交再次檢查授權、版本與最後管理者 invariant；`Idempotency-Key` 防止重試重複套用。

**Alternatives considered:** 只依登入時的 MFA 無法防止長 session 風險；只靠前端確認可被繞過；無 optimistic concurrency 會覆蓋其他管理者變更。

## Decision: audit outbox + 獨立 append-only evidence store

**Rationale:** outbox 與業務變更同交易，relay 至受限寫入的 append-only/WORM-compatible store；event 使用唯一 ID、序號、hash chain 與定期簽章 checkpoint，查詢/匯出也產生 audit。敏感欄位採白名單與遮蔽。application log 不取代 audit evidence。

**Alternatives considered:** 同一資料表 hash chain 可被儲存管理員一併重寫；只記 application log 不具證據完整性；2PC 複雜且 transactional outbox 已足夠。

## Decision: 分層測試與 Expand-Contract 交付

**Rationale:** Vitest/Vue Test Utils 覆蓋 UI；xUnit 覆蓋 policy/domain；WebApplicationFactory + Testcontainers 覆蓋真實資料庫交易、隔離與 migration；OpenAPI contract 驗證前後端；Playwright 覆蓋關鍵旅程；SAST/SCA/ZAP 覆蓋安全。PR 要求核心授權 95% coverage 與所有 allow/deny 案例，release 另做 migration、restore、rollback 與效能驗證。Schema 以 expand-migrate-contract 避免不可逆 rollback。

**Alternatives considered:** 全部 E2E 太慢且難診斷；mock DB 無法驗證 SQL/constraint/transaction；destructive down migration 可能遺失合法新資料。

## 已解決的設計 unknowns

- 平台/租戶角色邊界：明確分層，無隱式繼承。
- 權限字典：`resource/action/scope`，default deny；正式字典由 permission seed/契約維護。
- 最後管理者：有效租戶至少一名可登入且具關鍵管理權限者，變更時交易鎖定並阻擋無替代者。
- re-auth：短期、一次性、綁定 canonical payload hash；實際 TTL 由安全設定提供，預設 10 分鐘。
- 跨租戶：明確 target tenant set、平台級權限、理由與稽核；v1 限定合理集合大小並由 API 驗證。
- 分頁：伺服器端 cursor pagination，固定排序 `createdAt,id`。
- 冪等：key 以 actor + operation scope + endpoint 作用域；相同 key 不同 payload 回傳 conflict。
- 稽核保留：至少 90 天；業務資料 logical removal，evidence store 另依組織保留政策封存。
