---
name: sailflow-runtime-commands
description: >-
  Runs sailflow process commands in a host: CreateRunBuilder, StartProcess,
  RunProcess, Reject/SendBack/Transfer and other OA verbs via WorkflowService and
  WfExecutedResult. Use when implementing start/approve pages, operation handlers,
  ButtonsOperation, or debugging Start/Run failures.
---

# sailflow · 发起与办理命令

流转入口：**`SailClient.CreateRunBuilder` → 填入参袋 → `Start`/`Run`/…** 或 `IWorkflowService.*Process(FlowCommandContext)`。

## 心智

| 概念 | 说明 |
|------|------|
| `RunBuilder` | **B · 请求级**建造会话；每次 `new` |
| `FlowCommandContext` | 入参袋（ProcessId / TaskId / Biz* / Conditions / NextPerformers…） |
| `WorkflowService` | **H · 无状态**执行器；持 `SailClient` |
| `WfExecutedResult` | 成功 / 校验拒绝 / 失败；Gate Reject ≠ 事故异常 |

产品办理条：按钮码表 → `ISailOperationHandler` → 引擎 `*Process`。业务代码**不要**绕过壳直接 Complete 引擎内部任务。

## 发起

```csharp
var exec = client.CreateRunBuilder(userId, userName)
    .UseProcess(processId, version: "1")   // Guid 或 ProcessCode
    .UseBiz(bizPk, bizChannel, bizName: "请假")
    .IfCondition("days", "3")              // 可选：连线条件袋
    .NextStep(firstHopPerformers)          // 首跳需显式选人时
    .Start();

if (!exec.IsSuccess /* 以实际 API 为准 */)
{
    // 读 ReasonCode / Message；Gate 拒绝走校验通道
}
```

要点：

- `UseBiz`：`BizPK` / `BizChannel`（常 ≡ FormCode）写进实例，供回写与查询
- 首跳 `selectModel=Pick` 时常要 `NextStep` 或预选管道
- 对照：`samples/demos/miniapi` → `POST /api/demo/runtime/start`

## 办理（通过 / 驳回）

```csharp
// 通过
client.CreateRunBuilder(userId, userName)
    .OnTask(taskId)
    .IfCondition(...)          // 需要时
    .NextStep(...)             // 需要选下一办理人时
    .Run();

// 驳回（≠ 退回）
client.CreateRunBuilder(userId, userName)
    .OnTask(taskId)
    .Reject();
```

| 口语 | ButtonId | 引擎 |
|------|----------|------|
| 通过 | `Approve` | `RunProcess` |
| 票签 | `VoteSubmit` | `RunProcess`（Collaborate + Vote；态度 Yes/No/None；码表默认关） |
| 驳回 | `Reject` | `RejectProcess` |
| 退回 | `SendBack` | `SendBackProcess` |
| 转办 | `Transfer` | `TransferProcess`（本节点交人，不推进） |
| 委派 | `Delegate` | `DelegateProcess`（办结 CAS 重开原 `TaskId` 回转；码表默认关） |
| 加签 | `SignForward` | `SignForwardProcess`（前/后/并）。前加签尽席重开原 `TaskId`，点火 `Reopened` |
| 减签 | `RemoveAssignee` | `RemoveAssigneeProcess`（禁减至 0；码表默认开） |
| 改派 | `ChangeAssignee` | `ChangeAssigneeProcess`（差量改当前节点全集；码表默认关） |
| 加人 | `AddAssignee` | `AddAssigneeProcess`（扁节点增量加人；不压加签栈；码表默认关） |
| 协办 / 知会 | `AddAssist` / `AddInform` | 对应 `*Process`（role=1 / 2；码表默认关） |
| 认领 | `TakeOn` | `TakeOnProcess`（仅 Race / GroupRace；独占、不推进） |
| 催办 | `Urge` | `UrgeProcess`（发 `Urged`，不改状态；码表默认关） |
| 沟通 / 阅办 / 收回 | `Consult` / `Acknowledge` / `RecallConsult` | 对应 `*Process` |
| 抄送 | `Copyto` | Host 通道（≠ Notifier）。拍板：`FlowOperation.Copyto`，仍不进办理条 Gate |
| 撤回 / 重发 | `Withdraw` / `Resend` | 对应命令 |
| 跳转 / 关闭 | `Jump` / `Close` | 管理向 |
| 终止 / 作废 | `Terminate` / `Discard` | 对应 `*Process`（码表默认关） |
| 修订 / 反转 | `Revise` / `Reverse` | 对应 `*Process`（码表默认关）。反转 ≠ 退回；办结 / 终止 / 取消 / 作废后可返签，运行中拒绝 |
| 取消 / 挂起 / 恢复 | （码表未进） | `CancelProcess` / `SuspendProcess` / `ResumeProcess`（引擎有；产品暂缓） |

会签 / 或签 / 抢办是 **Leave 办理模式**，不是按钮。

## 办理条接线（产品宿主）

```text
ButtonsOperation(buttonId)
  → ISailOperationHandler（SupportedButtonIds）
  → WorkflowService.*Process
  → 成功后 NotifyAfterOperation → FormBiz OnConsent / OnBack / OnCancel
```

- 注册：`services.AddSailOperationHandlers()`
- 码表与节点 `sf:ButtonsSetting` 对齐；默认关的动词须节点或宿主显式打开
- 运维代操作可置 `FlowCommandContext` 特权位（跳过「仅本人」等）；普通办理勿设

## 异步口径

- 引擎 `*Async` **禁止**用 `Task.Run` 冒充；过渡期可为 `FromResult(同步)`
- 不想堵请求线程：在**宿主**自行队列 / offload
- `HookMode.AsyncOutbox` 是可靠旁路，与 IO 异步两维勿混称

## 查询

- 待办 / 已办：`WorkflowQueryService` 或宿主封装的分页 API
- 下一跳预览：`GetNextStepInfo` / `GetNextActivityTree` 等（需有效 Task / Context）
- 进度按业务主键：`QueryProgressByBizPKs`（biz.query；≤1000）

## 深链

- 能力基线 §3：`doc/sail/特性说明-引擎能力基线.md`
- 动词解说：`doc/helps/解说-办理动词.md`
- 命令链路：`doc/sail/dev/开发手册-OA命令执行链路.md`
- 按钮能力：宿主 `sleveen-admin/doc/sailflow-buttons-capability.md`
