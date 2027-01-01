---
name: sailflow-biz-form
description: >-
  Integrates host business documents with sailflow approval facade: ISailApprovalBusiness,
  ISailFormBizHandler, BizChannel, OnSubmit/OnFinish/OnAborted, OnNextStepPrepare, status writeback.
  Use when hanging a business form on a process, writing approval status back, or adding
  WfBizForm-style submit/start APIs.
---

# sailflow · 业务单挂审批

**流转走引擎命令；业务表读写与 Status 走审批门面 / FormBiz。** 一业务一类 Handler。

## 正统路径

```csharp
// MS DI
services.AddSailFormBiz();                 // Registry + Host + 内置样例
// 或：services.AddScoped<ISailFormBizHandler, PurchaseHandler>();

// Builder
builder.UseApprovalBusinessForHostFormBiz();
// 等价展开：AddApprovalBusiness + UseApprovalBusiness
// （Sync Lifecycle Hook + Completing Gate）
```

Handler 声明 **`BizChannel`**（与 Runner 对齐）；同通道重复登记 → 构建失败。旧名 `FormCode` 已废弃，HTTP 仍可把 FormCode 当作 BizChannel 别名。可选 `GroupCodes` / `AppTypes` / `ProcessIds` 进一步收窄生效范围。条件袋在 `OnNextStepPrepare(NextStepRouteBuilder route)` 里用 `route.IfCondition<TPrepare>(order)` 登记。

## 生命周期

| 方法 | 时机 | 典型写库 |
|------|------|----------|
| `OnInit` / `OnQuery` | 打开 / 回填 | 读业务表 |
| `OnSubmit` | 首次提交 | 插行；写出 **BizPK** / Conditions；Status=审批中 |
| `OnStarted` | Start 成功 | 回写 ProcessInstanceId |
| `OnCompleting` | Gate 办理前 | Reject 或抛错拦下 |
| `OnConsent` | 同意成功 | 进度文案；**不**写终态 |
| `OnBackToModify` | 退回成功 | 退回修改态 |
| `OnCancel` | Close/Reject… 旁路 | 可选中间态 |
| `OnFinish` | **到达 End** | approved / rejected → 终态 |
| `OnAborted` | **未到 End** 终局 | withdraw / discard / terminate / close… |

基类：`SailApprovalBusinessBase` / 宿主 `SailFormBizHandlerBase`（以仓内类型为准）。

## 发起壳顺序

```text
OnSubmit（落业务单）
  → StartProcess（UseBiz(BizPK, FormCode)）
  → OnStarted（回写实例 Id）
```

宿主 API 形态参考：`WfBizForm/Submit|Init|Query`（产品仓）。未注册 FormCode → 明确错误，不静默空转。

## 强一致回写

- 终态：`UseApprovalBusiness` → Sync Hook，**必须用 `ctx.Kit` 同事务**
- FailFast：抛错即失败；糖层不承诺独立故障态重试
- **禁止**：Notifier 里写复杂 Status；Sync Hook 另开同库连接
- 老业务无门面：可自挂 Sync `IFlowHook`，按 Match/BizChannel 过滤

## 与办理动词正交

| 能力 | 归属 |
|------|------|
| 通过 / 退回 / 转办… | 办理条 → `*Process` |
| 业务 Status / 字段 | FormBiz / ApprovalBusiness |
| 待办推门户 | Notifier（另专题） |
| BPMN `sf:bizStage` / `sf:bizState` / `sf:bizCode` | 引擎不解释；宿主自读（见 [特性说明-业务接线](../../sail/特性说明-业务接线.md)） |

## DIY 检查单

- [ ] 新业务实现一类 Handler，`BizChannel` 稳定
- [ ] 需要补条件袋时 override `OnNextStepPrepare`
- [ ] Submit 写出 BizPK；Start 带同一 BizChannel
- [ ] Finish / Aborted 幂等
- [ ] Completing 只做闸门，不做重 IO
- [ ] 不进 pure；不改 Assignee / 活动图语义

## 深链

- `doc/sail/特性说明-业务接线.md`
- `doc/sail/OA/专题-审批业务门面.md`
- `doc/sail/OA/专题-业务状态回写.md`
- 宿主：`sleveen-admin/doc/sailflow-form-biz-handler.md`
