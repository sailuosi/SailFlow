---
name: P0 audit fixes
overview: 按审计 §6 顺序修复全部 P0（A/B/C/D/1–3）：引擎与 sailflow.biz 在 sailflow 仓落地；宿主 oa-demo / sleveen-admin 临时 ProjectReference 联调验证。本波不做包升版/bump；EndState CAS 仍分期。
todos:
  - id: p0a-biz-dto
    content: sailflow.biz：SailFlowCommandRequest + ToTaskContext/ToManageContext
    status: completed
  - id: p0a-host
    content: oa-demo + sleveen-admin：Wf2Xml/嵌套 DTO/FE 改绑 Request
    status: completed
  - id: p0b-service-pi
    content: "WorkflowService：办理入口强制 PI，禁 biz: 回落；Start 豁免；kit 同规"
    status: completed
  - id: p0b-host-fe-pi
    content: 双宿主：buildContext 传 PI；EnsureContextProcessInstanceId 兜底
    status: completed
  - id: p0c-reject
    content: Reject：BackwardType.Reject + null BackSrc + 去掉 SendBack；取消范围对齐 SendBack
    status: completed
  - id: p0d-signforward
    content: EvaluateContainerAndBubble：Before 尽席先 EnsureDeferredInitiatorTask 再评塌缩
    status: completed
  - id: p0-subprocess-mi
    content: SubProcess/Nested CompleteWorkItem 对齐 MultiSignTogether Leave + 有序唤醒
    status: completed
  - id: p0-tests-doc
    content: 双宿主临时 ProjectReference 联调测；补引擎单测；审计文档回写（不做包升版）
    status: completed
isProject: false
---

# P0 审计项修复计划（oa-demo + sleveen-admin）

## 范围与边界

- **引擎 / biz**：[`E:\coding\gitee\my\sailflow`](E:\coding\gitee\my\sailflow)（`sailflow.engine` + 预置 DTO 进 `sailflow.biz`）
- **宿主**：仅 [`samples/demos/oa`](E:\coding\gitee\my\sailflow\samples\demos\oa) 与 [`E:\coding\gitee\my\sleveen-admin`](E:\coding\gitee\my\sleveen-admin)（两边 `backend/sailflow` + `web/.../SailOperationBar` 基本同构，改动需双仓对齐）
- **联调验证**：双宿主 **临时** 将 `sailflow.biz` 的 `PackageReference` 改为指向 [`src/biz/host/sailflow.biz.csproj`](E:\coding\gitee\my\sailflow\src\biz\host\sailflow.biz.csproj) 的 `ProjectReference`（sleveen 开发用 csproj 已是 ProjectReference 则保持；publish 侧若仍是包引用则临时改项目引用以便验证）。**不** bump / 打包
- **本波全部 P0**：A、B、C、D、1、2、3
- **本波不做**：包升版 / `SailflowBizPackageVersion` bump / 打包发布；`EndState`/`Transfer` CAS（P0-B 分期）；全部 P1/P2

```mermaid
flowchart TB
  subgraph host [Host oa-demo and sleveen-admin]
    FE[SailOperationBar buildContext]
    Ctrl[Wf2XmlController]
  end
  subgraph biz [sailflow.biz]
    Req[SailFlowCommandRequest]
    Map[ToTask / ToManage]
  end
  subgraph eng [sailflow.engine]
    Svc[WorkflowService PI guard]
    Rej[WfRuntimeManagerReject]
    SF[MultiSignForward]
    Sub[SubProcess MI]
  end
  FE -->|Request + PI| Ctrl
  Ctrl --> Req --> Map --> Svc
  Svc --> Rej
  Svc --> SF
  Svc --> Sub
```

实施顺序与审计 §6 一致：A → B → C/D → 1～3 → 测与文档回写。

---

## 1. P0-A · HTTP 禁绑 `FlowCommandContext`

**已定决策**：`sailflow.biz` 预置命令 Request + `ToTaskContext` / `ToManageContext`；引擎不改 `AdminOps` 语义。

**biz**

- 新增 [`src/biz/host/src/Command/SailFlowCommandRequest.cs`](E:\coding\gitee\my\sailflow\src\biz\host\src\Command\SailFlowCommandRequest.cs)：镜像办理字段（TaskId / ProcessInstanceId / BizPK / Conditions / 加签退回等），**不含** `AdminOps`、`UserId`、`UserName`
- `ToTaskContext(userId, userName)` → `AdminOps=false`；`ToManageContext(...)` → `AdminOps=true`
- 对照样板：[`WfBizStartController`](E:\coding\gitee\my\sailflow\samples\demos\oa\backend\sailflow\src\common\runtime\Controller\WfBizStartController.cs)

**宿主（oa-demo + sleveen-admin 各改一份）**

- [`Wf2XmlController.Runtime.cs`](E:\coding\gitee\my\sailflow\samples\demos\oa\backend\sailflow\src\common\runtime\Controller\Wf2XmlController.Runtime.cs)：所有 `[FromBody] FlowCommandContext` 办理/运维动作改为 `SailFlowCommandRequest`
  - 办理：登录串 → `ToTaskContext` → 现有 `EnsureContext*` / `_workflowService.*`
  - Admin*：`ToManageContext` → 保留 `EnrichAdminRunner` + `RequireSensitiveOp`
- [`SailButtonsOperationRequest`](E:\coding\gitee\my\sailflow\samples\demos\oa\backend\sailflow\src\common\runtime\Dto\SailButtonsOperationRequest.cs) / `LoadOpinionConditionsRequest`：嵌套 Context 改为 Request
- [`SailAuthIdentity.BindContext`](E:\coding\gitee\my\sailflow\samples\demos\oa\backend\sailflow\src\dialect\Auth\SailAuthIdentity.cs)：只写身份到已投影 Context
- FE [`runtime.ts`](E:\coding\gitee\my\sailflow\samples\demos\oa\web\src\widgets\sailflow\common\api\runtime.ts) + [`SailOperationBar.vue`](E:\coding\gitee\my\sailflow\samples\demos\oa\web\src\widgets\sailflow\common\components\handle\SailOperationBar.vue)：载荷对齐 Request（停发可伪造 UserId）；sleveen 同步

**验收**：普通 `*Process` / `ButtonsOperation` 带伪 `AdminOps`/`UserId` → 映射后仍为登录人且非运维；仅 Manage 入口为 AdminOps。

---

## 2. P0-B · 办理强制 `ProcessInstanceId`，禁回落 `biz:`

**已定决策**：硬校验在 `WorkflowService`；Start 豁免；`ToTask`/宿主补 PI 仅辅助；CAS 分期不做。

**引擎**

- [`WorkflowService.ProcessExecution.cs`](E:\coding\gitee\my\sailflow\src\core\pure\engine\src\Service\WorkflowService.ProcessExecution.cs)
  - `RunAction` / `CommitOnSuccess`（及 async）：非 Start 时 `ProcessInstanceId` 空 → 立即失败（明确 ReasonCode），**不** Acquire
  - `ResolveInstanceLockKey`：办理路径只认 `pi:{id}`；去掉办理向的 `biz:` 回落。Start / StartByMessage 仍可用 `biz:`（尚无实例）
  - kit 重载（`Run(kit,…)` / Transfer 等办理向）：同一套「必有 PI」规则，避免旁路

**宿主 + FE**

- [`SailOperationBar.vue`](E:\coding\gitee\my\sailflow\samples\demos\oa\web\src\widgets\sailflow\common\components\handle\SailOperationBar.vue) `buildContext`：补 `ProcessInstanceId`（与已有 `approveProcessInstanceId` 同源）；sleveen 同步（运维对话框已传 PI，保持）
- 宿主新增 `EnsureContextProcessInstanceId`（镜像 `EnsureContextActivityInstanceId`，从 TaskView 补）；补不到交由 Service 失败
- Admin 路径继续依赖 `EnrichAdminRunner` 补 PI

**验收**：缺 PI 的办理立即失败；有 PI 时锁键均为 `pi:`；Start 不要求 PI。

---

## 3. P0-C · Reject 不再写成 SendBack / BackSrc

**选定修法**：独立 `BackwardTypeEnum.Reject`，落点**不写** `BackSrc`，去掉 `aim.SendBack`；取消范围对齐 SendBack（`IsCancellingBrothersNode`，不再整实例盲取消 Ready/Running）。

**引擎**

- [`BackwardTypeEnum.cs`](E:\coding\gitee\my\sailflow\src\core\pure\engine\src\Common\BackwardTypeEnum.cs)：新增 `Reject = 4`；实体注释同步
- [`WfRuntimeManagerReject.cs`](E:\coding\gitee\my\sailflow\src\core\pure\engine\src\Core\Runtime\WfRuntimeManagerReject.cs)：
  - `BackwardTypeEnum.Reject` + `TransitionTypeEnum.Backward`（对照 [`WfRuntimeManagerReverse`](E:\coding\gitee\my\sailflow\src\core\pure\engine\src\Core\Runtime\WfRuntimeManagerReverse.cs)）
  - 删除 `aim.SendBack(...)`；驳回人 AI 用 Complete 收口，勿落 Sendbacked
  - 兄弟取消改为与 SendBack 同策略
- [`NodeMediatorBackward.cs`](E:\coding\gitee\my\sailflow\src\core\pure\engine\src\Core\Pattern\NodeMediatorBackward.cs)：`backwardType == Reject` 时 `backSrcActivityInstanceId` 传 **null**（保留 BackOrg 若现有）

**宿主**：Workbench 已按 `HasBackSrc` 驱动 Resend；引擎不写 BackSrc 后 oa/sleveen 办理台自动露「通过」、藏「返送退回人」——一般**无需**改 FE，仅回归。

**验收**：Reject Previous → 落点无 `BackSrc`、`HasBackSrc=false`；Terminate 路径不变。

---

## 4. P0-D · 前加签尽席后重建发起人待办

**选定修法**：控制流——Before 加签在 `NotPassed` 塌缩**之前**强制 `EnsureDeferredInitiatorTask`（不单独改 completeCount 公式）。

**引擎**

- [`NodeMediatorMultiSignForward.EvaluateContainerAndBubble`](E:\coding\gitee\my\sailflow\src\core\pure\engine\src\Core\Pattern\NodeMediatorMultiSignForward.cs)（约 112–132）：
  1. Leave 得 `NotPassed`（或尽席）且容器为 `SignForwardBefore`
  2. Suspended 子席已空，且发起人尚无合格打开待办（与 `EnsureDeferredInitiatorTask` 现有谓词一致）
  3. 调用 `EnsureDeferredInitiatorTask`，反馈 Waiting，**return false**（不 Collapse）
  4. 补建后可选再评 Leave；发起人席回来后应 Waiting/Passed，而非误 NotPassed
- [`EnsureDeferredInitiatorTask`](E:\coding\gitee\my\sailflow\src\core\pure\engine\src\Core\Pattern\NodeMediatorMultiSignForward.cs)（约 252–278）复用，不新开旁路

**宿主**：无协议变更；oa-demo / sleveen-admin 用前加签样例回归即可。

**验收**：前加签 1～N 人全部同意 → 发起人待办重建且可再批；中间席串行仍正常。

---

## 5. P0-1 / P0-2 / P0-3 · 子流程会签对齐扁节点

**选定修法**：`NodeMediatorSubProcess` / `Nested` 的 `CompleteWorkItem` 会签块整段替换为与 [`NodeMediatorMultiSignTogether`](E:\coding\gitee\my\sailflow\src\core\pure\engine\src\Core\Pattern\NodeMediatorMultiSignTogether.cs) 同构；子流程唤醒继续 `RecallSubProcess`。

**引擎（两文件同改）**

- [`NodeMediatorSubProcess.cs`](E:\coding\gitee\my\sailflow\src\core\pure\engine\src\Core\Pattern\NodeMediatorSubProcess.cs) ~80–172
- [`NodeMediatorSubProcessNested.cs`](E:\coding\gitee\my\sailflow\src\core\pure\engine\src\Core\Pattern\NodeMediatorSubProcessNested.cs) ~80–172

替换后逻辑：

1. 子 AI Complete 后 `GetById(kit, mainActInstanceId)`
2. `EvaluateLeaveOnActivity(kit, fromChild, main)`
3. Passed → 完成主 AI + `CancelUnCompletedMultipleInstance`
4. NotPassed → `ApplyLeaveVetoAsReject`（与扁会签一致）
5. Waiting + Sequence → `OrderBy(CompleteOrder)` 取 `suspended[0]` Ready + `RecallSubProcess`（**禁止** `sqList[CompleteOrder]` 下标、**禁止**空列表 `Max()`）
6. 删除并行分支手写 `completedCount/allCount` 整数除法与「只查 Suspended」比例

**宿主**：无协议变更；有子流程会签模型的环境回归。

**验收**：Sequence ≥3 席按序唤醒；末席办结不崩且主 AI 可完成；Parallel 能按 Leave 离开。

---

## 6. 测试与文档

**联调方式（临时 ProjectReference）**

- oa-demo / sleveen-admin 的 `SleveenAdmin.Sailflow*.csproj`：验证期改为  
  `ProjectReference` → `E:\coding\gitee\my\sailflow\src\biz\host\sailflow.biz.csproj`  
  （注释或去掉对应 `PackageReference Include="sailflow.biz"`；sleveen 开发 csproj 已是该路径则直接用）
- 引擎改动随宿主编译一并验证；**本波不恢复包引用、不升版**（恢复 NuGet 另议）

**单测（优先 `src/tests/sailflow.engine.tests`）**

- P0-A：Request 映射后无 AdminOps；ToManage 才为 true
- P0-B：缺 PI → Service 失败；有 PI → 锁键 `pi:`；Start 豁免
- P0-C：Reject 落点 `BackSrc` 空、BackwardType=Reject
- P0-D：尽席 → 发起人任务出现（扩 `SignForwardStackLeaveTests` 或 mediator 测）
- P0-1～3：SubProcess Sequence/Parallel 办结路径

**宿主回归清单（在临时 ProjectReference 下跑）**

- 办理条同意 / 运维转办同实例互斥观感（同 `pi:`）
- 驳回 Previous：不露 Resend
- 前加签回本人
- 子流程会签（若样例模型具备）

**交付**

- 回写 [`doc/audit/审计-纯BUG漏洞-引擎运转与实现偏差-2026-12-17.md`](E:\coding\gitee\my\sailflow\doc\audit\审计-纯BUG漏洞-引擎运转与实现偏差-2026-12-17.md) 各 P0「落地」状态
- **不做** 打包升版 / bump

---

## 双宿主落点速查

| 层 | oa-demo | sleveen-admin |
|----|---------|---------------|
| 控制器 | `samples/demos/oa/backend/sailflow/.../Wf2XmlController.Runtime.cs` | `backend/sailflow/.../Wf2XmlController.Runtime.cs` |
| 办理条 | `samples/demos/oa/web/.../SailOperationBar.vue` | `web/.../SailOperationBar.vue` |
| 引擎消费 | 临时 `ProjectReference` → `sailflow.biz.csproj` | 同左（开发 csproj 已是则保持） |
