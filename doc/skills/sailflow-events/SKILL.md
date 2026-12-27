---
name: sailflow-events
description: >-
  Wires sailflow Gate, Hook, Notifier and Outbox Drain in host projects. Use when
  adding pre-send validation, business status writeback, todo push, email/IM notify,
  AsyncOutbox, or debugging hook/outbox failures.
---

# sailflow · Gate / Hook / Notifier / Outbox

钩子口径按 2026-12-23 拍板已落地。现行内部契约见 `doc/sail/theme/专题-钩子回调契约.md`。

## 选型

| 组件 | 时机 | 能否阻断 | 典型用途 |
|------|------|----------|----------|
| **Gate** | 落库推进前 | ✅ Reject | 金额/权限/单据状态 |
| **Hook Sync** | 成功后同事务 | ⚠️ 异常回滚 | 业务 Status 强一致回写 |
| **Hook AsyncOutbox** | 入队同事务，消费后台 | ❌ | 可重试旁路 |
| **Tx 生命周期** | commit 后 / 失败 | ❌ BestEffort | 观测、审计旁路 |
| **Notifier** | 待办生命周期 | ❌ | 邮件 / IM / 门户；默认 Outbox |
| **Tasks Notifier** | 一次办理 Scope 收成批 | ❌ | `AddTasksNotifier` / `ITasksNotifier`；按 PI 拆批。旧 `ITaskNotifier` 仍逐条 Drain |

- Gate ≠ Assignee 算人
- Notifier ≠ 抄送（抄送独立通道；Hook `Operation` 为 `Copyto`）
- 重开待办订 `OnTaskReopened`；只订 `OnTaskCreated` 收不到重开。订阅 `TaskKinds` 须含 `Reopened`
- 活动 Hook 的 `Operation` 是真实办理动词
- `ActivityCodes` 名单非空且 `ActivityCode` 为空则不命中
- 强一致回写**不要**只靠 Notifier / Channel

## 主路径顺序

```text
Gate → 内核写库 → Sync Hook → Async/Notifier 入 sf_hook_outbox
  → Success commit → OnTransactionCommitted（信封外）
Drain → 认领 Pending → Handler → Succeeded / 重试 / Dead
```

## 挂载

```csharp
builder
    .UseBizJson()
    .UseFlowAspects(b =>
    {
        b.AddGate<FinancePreSendGate>(o =>
        {
            o.ProcessCodes = new[] { "EXPENSE" }; // 默认 Whitelist
        });

        b.AddHook(new FinanceAggregateHook(), o =>
        {
            o.ProcessCodes = new[] { "EXPENSE" };
            o.Events = new[] { EventFireTypeEnum.OnProcessContinued };
            o.Mode = HookMode.Sync; // 或 AsyncOutbox
        });

        b.AddNotifier(new MyHttpNotifier(url), o =>
        {
            o.Match = HookMatch.All;
            o.TaskKinds = new[]
            {
                TaskNotifyKind.Created,
                TaskNotifyKind.Reopened,
                TaskNotifyKind.Completed,
                TaskNotifyKind.Cancelled
            };
        });

        // 动作批：一次办理按 PI 收成 TasksNotifyContext
        // b.AddTasksNotifier<MyTasksNotifier>();
    })
    .UseHookOutboxDrain(autoStart: true);
```

委托糖：`AddHook("name", ctx => { … }, o => …)`。

## 实现骨干

```csharp
public sealed class FinancePreSendGate : IFlowGate
{
    public string Name => "finance.pre-send";
    public HookResult Validate(FlowHookContext ctx)
    {
        // 禁写流程变量、打慢外部网关
        // return HookResult.Reject("AMOUNT_TOO_HIGH", "超额需特批");
        return HookResult.Ok();
    }
}

public sealed class FinanceAggregateHook : IFlowHook
{
    public string Name => "finance.aggregate";
    public void Handle(FlowHookContext ctx)
    {
        // Sync：用 ctx.Kit 同库回写；禁止另开连接
        // Async：由 Drain 调同一方法
    }
}

// 待办推送：优先 TaskNotifyChannelBase / ReliableTaskNotifierBase
public sealed class MyHttpNotifier : ReliableTaskNotifierBase
{
    public override string Name => "host.http";
    protected override async Task SendCoreAsync(TaskNotifyContext ctx, CancellationToken ct)
    {
        // 失败须抛出 → Outbox 退避；禁止「入队即成功」当送达
    }
}
```

可丢旁路：`BestEffortFlowHookBase` + 注册 `Mode=Sync`（见最佳实践 §9.1）。

## 宿主能力包

把开关、建表、Drain、addNotifier **收进** `UseXxx`（PostBuild），例如门户推送。组合根只留一行。见 [sailflow-capability-pack](../sailflow-capability-pack/SKILL.md)。

## 红线

- Sync Hook 内另开同库连接 → 死锁 / 丢一致
- 复杂业务回写塞进 Notifier
- 未 `UseBizJson` 就启 Drain
- Gate Reject 当系统异常抛给前端（应映射 `WfExecutedResult`）

## 深链

- 教程：`doc/helps/教程-事件体系Gate-Hook-Notifier-Outbox.md`
- 设计：`doc/sail/特性设计-回调与事件.md`
- 副作用：`doc/sail/特性说明-副作用可靠性.md`
- 待办推送专题：`doc/sail/OA/专题-待办推送.md`
