# SailFlow 事件体系完整使用教程（Gate / Hook / Notifier / Outbox）

> 状态：使用教程。钩子口径按 **2026-12-23 拍板** 已落地：`OnTaskReopened`、活动 Hook 真实动词、`ActivityCode` 定位不到留空、`FlowOperation.Copyto`。  
> 设计全文：[特性设计-回调与事件.md](../sail/特性设计-回调与事件.md) · 内部契约：[专题-钩子回调契约.md](../sail/theme/专题-钩子回调契约.md) · 能力基线：[特性说明-引擎能力基线.md](../sail/特性说明-引擎能力基线.md) · 生命周期：[特性说明-生命周期.md](../sail/特性说明-生命周期.md)  
> 产品专题（待办推送）：[OA/专题-待办推送.md](../sail/OA/专题-待办推送.md)  
> 批档通知 / 办理壳（高负荷）：[特性设计-回调与事件.md §9.1b](../sail/特性设计-回调与事件.md) · [特性说明-副作用可靠性.md §6.3](../sail/特性说明-副作用可靠性.md)（`AddNotifys` / `ExecuteAsync`；与本教程低延迟 `AddNotifier`+Outbox **分档**）  
> 源码主目录：`src/core/pure/engine/src/Plugin/Hooks/` · Outbox 表实体：`HookOutboxEntity`（`sf_hook_outbox`）

---

## 前置说明

- **按需开启**：不调用 `AddGate` / `AddHook` / `AddNotifier`（或总包 `UseFlowAspects`）时，主路径不跑业务回调；默认邮件须显式 `UseDefaultTaskMail()`。
- **分层**：契约与分发在 **pure 引擎**（`sailflow.engine`）；待办推送骨架与默认 SMTP 在 **ext/msg**（`sailflow.msg`）。不是「整套事件只在 ext」——扩展实现挂在引擎插槽上。
- **执行顺序（主路径，`XxxProcess` / Service 自管事务）**：

```
Gate（推进落库前，可 Reject）
  → 内核流转写库
  → Sync Hook（同事务；异常 FailFast 回滚）
  → Async Hook / Notifier 写入 sf_hook_outbox（同事务）
  → Success → commit
       → OnTransactionCommitted（信封外；Kit=null；BestEffort）
  → 非 Success / 异常 → 不 commit
       → OnTransactionFailed（信封外；Kit=null；BestEffort；异常再 rethrow）
  → 返回 WfExecutedResult
后台 Drain
  → 认领 Pending → 调 Handler → Succeeded / 重试 / Dead
```

- **核心上下文**：
  - Gate / Hook：`FlowHookContext`（事务生命周期另有 `FailureException` / `ExecutedStatus` / `FailureMessage`）
  - Notifier：`TaskNotifyContext`
  - 二者均无「万能 FlowEventContext」；业务金额等请自行从业务库按 `BizPK` / 实例 Id 读取。
- **事务生命周期**：仅挂在 `CommitOnSuccess`；`Xxx(SQLBuilder kit,…)` 自带事务重载不唤起，事务边界由宿主自负。详见 [专题-事务一致性-引擎篇.md](../sail/theme/专题-事务一致性-引擎篇.md) T9。
- **Gate Kit**：Gate 与 Sync Hook 一样挂同事务 Kit，Gate 仍只读。
- **SignId**：永远是办理人 / 签订人。无单一待办（Start、Reverse、生命周期族、Jump 无本人待办、Close 关整席）留空。操作人由宿主登录体系提供。
- **Outbox 回放**：`SignId` / `Operation` 是入队快照，不是当前授权人。授权类判断走宿主登录体系或 Sync 路径。

---

## 一、四组件职责与选型

| 组件 | 时机 | 能否阻断流转 | 典型用途 | 异常影响 |
|------|------|--------------|----------|----------|
| **Gate**（`IFlowGate`） | 落库推进前 | ✅ `HookResult.Reject` | 金额/权限/单据状态/合规卡控 | 映射到 `WfExecutedResult`，不当事故异常；无推进副作用 |
| **Hook**（`IFlowHook`） | 成功后（同事务） | ❌（Async）/ ⚠️ Sync 可回滚 | 回写业务表、汇总、结束出单 | **Sync**：异常或超时 → FailFast 回滚主事务；**AsyncOutbox**：失败进 Outbox 重试，不拖垮已提交流程 |
| **Tx 生命周期 Hook** | commit 后 / 未提交失败 | ❌ | 观测、审计旁路、提交后通知 | **仅 Sync BestEffort**；不改 Success/原异常；`Kit=null`；禁 AsyncOutbox |
| **Notifier**（`ITaskNotifier`） | 待办生命周期旁路 | ❌ | 邮件 / IM / HTTP 推送 | 默认走 Outbox；通道失败可隔离（见 `TaskNotifyChannelBase`） |
| **Tasks Notifier**（`ITasksNotifier`） | 一次办理 Scope 收成批 | ❌ | 门户 / IM 批推 | `AddTasksNotifier`；提交前按 `ProcessInstanceId` 收成 `TasksNotifyContext`。旧 `ITaskNotifier` 仍逐条 Drain |
| **Outbox**（`sf_hook_outbox`） | Async Hook / Notifier 入队 | ❌ | 可靠补调、重试、死信复活 | 写入与流转同库事务；消费由 Drain 独立执行 |

**重要区分**

- Gate = **流转前业务校验**；待办人解析是 **Assignee / Selector 管道**，二者不是一回事（见 [特性说明-待办人管道.md](../sail/特性说明-待办人管道.md)）。
- Notifier ≠ 抄送；抄送应独立通道，不要塞进待办推送。
- 重开待办订 `OnTaskReopened`；只订 `OnTaskCreated` 收不到重开。订阅 `TaskKinds` 须含 `Reopened`。
- 动作批走 `ITasksNotifier` / `AddTasksNotifier`，与逐条 `ITaskNotifier`、高负荷 `ITaskNotifys` 分档。

---

## 二、启用事件能力（宿主初始化）

推荐用总包 `UseFlowAspects` 收拢，内层用可多次追加的 `AddGate` / `AddHook` / `AddNotifier`（**不是** `opt.AddGate` 那种单一 Options 对象）。

### 2.1 `Add*` 显式实例（可带构造参数）

```csharp
using sailflow.hosting;
using sailflow.events;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.msg.Hosting;

var client = SailClient.CreateBuilder(configuration)
    .UseDatabase(/* ... */)
    .UseFlowAspects(b =>
    {
        // Gate：推进前校验（仅 Sync）
        b.AddGate(new FinancePreSendGate(), o =>
        {
            o.ProcessCodes = new[] { "EXPENSE", "PAYMENT" };
            o.ActivityCodes = new[] { "finance_leader_approve" }; // 可选
            o.Order = 10;
        });

        // Hook：须声明 Events；默认 Mode = AsyncOutbox
        b.AddHook(new FinanceAggregateHook(), o =>
        {
            o.ProcessCodes = new[] { "EXPENSE" };
            o.Events = new[] { EventFireTypeEnum.OnProcessContinued };
            o.Mode = HookMode.AsyncOutbox;
            o.Order = 20;
        });

        // 委托形式（无需写 class）
        b.AddHook("biz.writeback", ctx =>
        {
            // 按 ctx.BizPK / ProcessInstanceId 回写业务表
        }, o =>
        {
            o.Match = HookMatch.All;
            o.Mode = HookMode.Sync;
            o.Events = new[]
            {
                EventFireTypeEnum.OnProcessContinued,
                EventFireTypeEnum.OnProcessRejected,
                EventFireTypeEnum.OnProcessSendBacked,
            };
        });

        // Notifier：须声明 TaskKinds；强制 AsyncOutbox（配 Sync 也会被改回）
        // 有参构造 → 只能 AddNotifier(new ...)，不能 AddNotifier<T>
        b.AddNotifier(new SampleHttpTaskNotifier("https://example/callback"), o =>
        {
            o.Match = HookMatch.All;
            o.TaskKinds = new[]
            {
                TaskNotifyKind.Created,
                TaskNotifyKind.Reopened,
                TaskNotifyKind.Completed,
                TaskNotifyKind.Entrusted,
            };
        });
    })
    .UseDefaultTaskMail()
    .UseHookOutboxDrain(o =>
    {
        o.MaxAttempts = 5;
        o.BatchSize = 50;
        o.PollInterval = TimeSpan.FromSeconds(5);
        o.LeaseSeconds = 120;
        o.ProcessingStaleSeconds = 300;
        o.SucceededRetentionDays = 7;
        o.DeadRetentionDays = 30;
    }, autoStart: true)
    .Build();

// Sync 软超时优先 FlowHookBase.TimeoutMs（默认 30s）；下列为未继承基类时的全局回退
// client.CapabilityOptions.SyncHookTimeoutMs = 30_000;
client.useLogLevel(SailLogLevel.Debug); // 开发看 sync-hook BEGIN/END
client.CapabilityMetrics = new InMemoryFlowCapabilityMetrics();
// client.HookOutboxDrainCts?.Cancel();
```

### 2.2 `Add*` 无参构造语法糖（推荐无依赖 Handler）

`AddGate<T>` / `AddHook<T>` / `AddNotifier<T>` ≡ `AddGate(new T(), configure)` 等同名实例重载，约束：`T : class, IFlowXxx, new()`（**必须有无参构造**）。  
`SailClientBuilder` 与 `ISailCollection` 均有同名扩展，可链式写在 Builder 上，也可写在 `UseFlowAspects` 回调里。

```csharp
// 无参 Gate / Hook（samples/demos/hooks 样例 FinancePreSendGate、FinanceAggregateHook 均满足 new()）
var client = SailClient.CreateBuilder(configuration)
    .UseDatabase(/* ... */)
    .AddGate<FinancePreSendGate>(o =>
    {
        o.ProcessCodes = new[] { "EXPENSE", "PAYMENT" };
        o.ActivityCodes = new[] { "finance_leader_approve" };
        o.Order = 10;
    })
    .AddHook<FinanceAggregateHook>(o =>
    {
        o.ProcessCodes = new[] { "EXPENSE" };
        o.Events = new[] { EventFireTypeEnum.OnProcessContinued };
        o.Mode = HookMode.AsyncOutbox;
        o.Order = 20;
    })
    // 自写无参 Notifier 时可用 AddNotifier；有参则改回 AddNotifier(new ...)
    .AddNotifier<ConsoleTaskNotifier>(o =>
    {
        o.Match = HookMatch.All;
        o.TaskKinds = new[] { TaskNotifyKind.Created, TaskNotifyKind.Reopened, TaskNotifyKind.Completed };
    })
    .UseDefaultTaskMail()
    .UseHookOutboxDrain(autoStart: true)
    .Build();
```

在总包内混用（与上面等价）：

```csharp
builder.UseFlowAspects(b =>
{
    b.AddGate<FinancePreSendGate>(o => o.ProcessCodes = new[] { "EXPENSE" });
    b.AddHook<FinanceAggregateHook>(o =>
    {
        o.ProcessCodes = new[] { "EXPENSE" };
        o.Events = new[] { EventFireTypeEnum.OnProcessContinued };
    });
    b.AddNotifier<ConsoleTaskNotifier>(o =>
    {
        o.Match = HookMatch.All;
        o.TaskKinds = new[] { TaskNotifyKind.Created };
    });

    // 需要注入服务 / 有参构造时用实例重载
    b.AddGate(new AmountLimitGate(billService), o => o.Match = HookMatch.All);
    b.AddNotifier(new SampleHttpTaskNotifier(callbackUrl), o =>
    {
        o.Match = HookMatch.All;
        o.TaskKinds = new[] { TaskNotifyKind.Created };
    });
});
```

无参 Notifier 示例（供 `AddNotifier<T>` 使用）：

```csharp
public sealed class ConsoleTaskNotifier : ITaskNotifier
{
    public string Name => "sample.console";

    public Task NotifyAsync(TaskNotifyContext ctx, CancellationToken ct)
    {
        Console.WriteLine($"[notify] {ctx.Kind} task={ctx.TaskId} user={ctx.SignId}");
        return Task.CompletedTask;
    }
}
```

| 写法 | 适用 | 注意 |
|------|------|------|
| `AddGate<T>` / `AddHook<T>` / `AddNotifier<T>` | 无参构造、无构造期依赖 | 内部 `new T()`，**不能**注入 `IBizBillService` 等 |
| `AddGate(instance)` / `AddHook` / `AddNotifier` | 有参构造、已解析好的实例 | 宿主自行 `new` 或从 DI 取出再传入 |
| `AddGate(name, validate)` 等委托重载 | 临时/短逻辑 | 不必单独建 class |

**注册要点**

| 项 | 现状 |
|----|------|
| Gate / Hook / Notifier 顺序 | 按 `HookRegistrationOptions.Order` 排序执行 |
| 默认 `Match` | `Whitelist`——必须配 `ProcessCodes` / `ProcessIds`，否则永远不命中；全局用 `Match = HookMatch.All` |
| Hook 默认 `Mode` | `AsyncOutbox` |
| Hook 未配 `Events` | **不会执行**（空数组视为不匹配） |
| Notifier 未配 `TaskKinds` | **不会推送** |
| 同名后注册 | 覆盖先前注册，并 `TraceWarning` |
| Build 后补挂 | `client.addGate` / `addHook` / `addNotifier`（小写）仍可用，优先在 Builder 声明 |

Biz 宿主别名：`UseBizHookOutboxDrain`、`UseBizTaskMail`（等价上述 Drain / 默认邮件）。

---

## 三、Gate 开发（前置拦截）

### 接口（真实）

```csharp
public interface IFlowGate
{
    string Name { get; }
    HookResult Validate(FlowHookContext ctx);   // 同步；非 Task
}
```

### `HookResult`

```csharp
HookResult.Ok();
HookResult.Reject(string message, string code = null, IEnumerable<HookValidationItem> details = null);
```

Reject 经 `WfExecutedResult.ApplyGateReject`：`Status = Failed`，带上 `Message` / `ValidationCode` / `ValidationDetails`。前端可用 `result.IsValidationReject()`（`Failed` 且 `ValidationCode != null`）区分业务拒绝与引擎事故。

### 示例：金额上限 Gate

上下文**没有**流程变量字典；从业务服务按单据 Id 查金额：

```csharp
public sealed class AmountLimitGate : IFlowGate
{
    private readonly IBizBillService _bills;

    public AmountLimitGate(IBizBillService bills) => _bills = bills;

    public string Name => "biz.amount-limit";

    public HookResult Validate(FlowHookContext ctx)
    {
        // 可选：只卡发起 / 继续
        if (ctx.Operation is not (FlowOperation.Start or FlowOperation.Run))
            return HookResult.Ok();

        var amount = _bills.GetAmount(ctx.BizPK);
        if (amount > 100_000m)
        {
            return HookResult.Reject(
                "单笔金额不能超过10万，请走专项审批通道",
                code: "AMOUNT_LIMIT",
                details: new[]
                {
                    new HookValidationItem { Field = "Amount", Message = "超过上限 100000" }
                });
        }

        return HookResult.Ok();
    }
}
```

文档样例（`samples/demos/hooks`）：`sailflow.external.Hooks.FinancePreSendGate`。

**适合**：Start / Run / Reject / SendBack / Transfer 等推进前规则。  
**不要**：Gate 内打慢外部 HTTP / MQ（会阻塞审批；超时体验差）。  
**日志**：当前**没有**独立 `GateRecord` 表；Reject 次数可走 `IFlowCapabilityMetrics.IncrementGateReject`，明细靠业务自记或 API 返回。

委托注册：

```csharp
builder.AddGate("finance.pre-send", ctx => HookResult.Ok(), o =>
{
    o.ProcessCodes = new[] { "EXPENSE" };
});
```

---

## 四、Hook 开发（流转后业务）

### 接口（真实）

```csharp
public interface IFlowHook
{
    string Name { get; }
    void Handle(FlowHookContext ctx);   // 同步；Async 时由 Outbox Worker 调同一方法
}
```

### Mode 语义（务必分清）

| Mode | 主路径行为 | 失败 |
|------|------------|------|
| `HookMode.Sync` | 当场 `Handle`（有 kit 也同线程）；软超时取自 `FlowHookBase.TimeoutMs`（默认 30s）或注册/全局回退；进度日志走 `Sail.Log`（BEGIN/END=Debug） | 异常 → `FlowSyncHookException`；超时 → `FlowSyncHookTimeoutException` → **回滚**（FailFast）。永久阻塞靠 BEGIN 无 END 归因 |
| `HookMode.AsyncOutbox`（默认） | 只插入 `sf_hook_outbox` | Worker 重试；超 `MaxAttempts` → `Dead`；**不**回滚已提交流转 |

用户若需要「流程已成功、业务副作用失败可补调」，必须用 **AsyncOutbox**，不要默认当成「Hook 永远不影响流程」。

### 示例：按操作更新单据

```csharp
public sealed class UpdateBillStatusHook : IFlowHook
{
    private readonly IBizBillService _bills;

    public UpdateBillStatusHook(IBizBillService bills) => _bills = bills;

    public string Name => "biz.update-bill-status";

    public void Handle(FlowHookContext ctx)
    {
        var bizId = ctx.BizPK;
        switch (ctx.EventType)
        {
            case EventFireTypeEnum.OnProcessContinued:
                _bills.SetAuditPass(bizId);
                break;
            case EventFireTypeEnum.OnProcessRejected:
                _bills.SetAuditReject(bizId);
                break;
            case EventFireTypeEnum.OnProcessSendBacked:
                _bills.SetReturned(bizId);
                break;
        }
    }
}
```

注册时务必带上对应 `Events`：

```csharp
builder.AddHook(new UpdateBillStatusHook(bills), o =>
{
    o.Match = HookMatch.All;
    o.Mode = HookMode.Sync; // 与流程同事务回写
    o.Events = new[]
    {
        EventFireTypeEnum.OnProcessContinued,
        EventFireTypeEnum.OnProcessRejected,
        EventFireTypeEnum.OnProcessSendBacked,
    };
});
```

文档样例（`samples/demos/hooks`）：`FinanceAggregateHook`（过滤 `OnProcessContinued`）。

**建议**

1. 本地 DB 强一致回写 → Sync Hook（短逻辑）；产品路径见 [OA/专题-业务状态回写.md](../sail/OA/专题-业务状态回写.md)。  
2. 跨服务 / 慢调用 → AsyncOutbox，或放到 Notifier。  
3. Async 消费路径按 `ProcessInstanceId` + `EventType`（或业务幂等键）做幂等。

---

## 五、Notifier（待办推送旁路）

### 接口（真实）

```csharp
public interface ITaskNotifier
{
    string Name { get; }
    Task NotifyAsync(TaskNotifyContext ctx, CancellationToken ct);
}
```

引擎在待办创建/完成等路径调用 `FireTaskLifecycle` → `EnqueueTaskNotifiers`（写入 Outbox）。注册时若写 `Mode = Sync`，注册表会**强制改回** `AsyncOutbox`。

### 推荐：继承 `TaskNotifyChannelBase`（`sailflow.msg`）

```csharp
public sealed class DingTalkTaskNotifier : TaskNotifyChannelBase
{
    public override string Name => "dingtalk.todo";

    // 需要 Outbox 感知失败并重试时改为 true（默认 false 会吞异常）
    protected override bool RethrowFailures => true;

    protected override async Task SendCoreAsync(TaskNotifyContext ctx, CancellationToken ct)
    {
        if (ctx.Kind != TaskNotifyKind.Created && ctx.Kind != TaskNotifyKind.Reopened)
            return;

        await DingApi.SendTodoAsync(new
        {
            ReceiverId = ctx.SignId,
            Title = "待审批",
            Content = $"单据 {ctx.BizPK} 等待您审批",
            InstanceId = ctx.ProcessInstanceId,
            TaskId = ctx.TaskId,
        }, ct);
    }
}
```

```csharp
builder.AddNotifier(new DingTalkTaskNotifier(), o =>
{
    o.Match = HookMatch.All;
    o.TaskKinds = new[] { TaskNotifyKind.Created, TaskNotifyKind.Reopened, TaskNotifyKind.Completed, TaskNotifyKind.Entrusted };
});
```

现成能力：

| API | 说明 |
|-----|------|
| `UseDefaultTaskMail()` / `UseBizTaskMail()` | 注册 `DefaultMailTaskNotifier`（`Name = default.mail`），`TaskKinds = Created, Reopened, Completed`，`Match = All` |
| `SampleHttpTaskNotifier` | POST JSON 到回调 URL 的样例 |

**说明**：引擎侧**没有**通用 `IOutboxPublisher.PublishAsync(topic, payload)`。Outbox 专用于已注册 Hook/Notifier 的上下文序列化投递；跨服务自定义主题请在业务侧另建消息表，或在 Notifier/Hook 内发 MQ（仍建议 Async）。

---

## 六、Outbox（事务可靠补调）

### 原理

1. Async Hook / Notifier 命中后，向 `sf_hook_outbox` 插入 `Pending`（与流转 **同一 SQLBuilder 事务**）。  
2. `UseHookOutboxDrain(..., autoStart: true)` 或手动 `HookOutboxWorker` / `HookOutboxDrainLoop` 轮询。  
3. CAS 认领 → `Processing`（带 `leased_until`）→ 调 Handler。  
4. 成功 → `Succeeded`；失败 → `Attempt++`，指数退避 `NextRetryAt`，再回 `Pending`；`Attempt >= MaxAttempts` → `Dead`。  
5. 语义：**至少一次**投递（at-least-once），消费端必须幂等。Dispatch 成功后、`MarkSucceeded` 前崩溃会再投同一行。

### 表：`sf_hook_outbox`（`HookOutboxEntity`）

| 列 / 属性 | 含义 |
|-----------|------|
| `Id` | 主键 |
| `Kind` | `Hook` / `Notify`（`HookOutboxKinds`） |
| `HandlerName` | 注册的 `Name` |
| `EventType` | 事件或 `TaskNotifyKind` 字符串 |
| `ProcessId` / `ProcessCode` / `ProcessInstanceId` / `ActivityInstanceId` / `TaskId` | 关联上下文 |
| `PayloadJson` | 序列化的 `FlowHookContext` 或 `TaskNotifyContext` |
| `Status` | `Pending` / `Processing` / `Succeeded` / `Failed` / `Dead` |
| `Attempt` / `NextRetryAt` / `LastError` | 重试 |
| `CreatedAt` / `UpdatedAt` / `LeasedUntil` | 时间与租约 |

死信**不是**独立 `DeadLetter` 表，而是同行 `Status = Dead`。

### 运维 API

```csharp
var outbox = client.ManagerFactory.HookOutbox;
using var kit = client.UseRunSQL();

var dead = outbox.QueryDead(kit, limit: 50, processCode: "EXPENSE", handlerName: "dingtalk.todo");
outbox.ResetDeadBatch(kit, dead.Select(d => d.Id.Value)); // Dead → Pending
// 或 outbox.ResetAllDead(kit, limit: 500);

outbox.CountByStatus(kit, HookOutboxStatus.Pending);
outbox.PurgeExpiredTerminal(
    kit,
    client.HookOutboxOptions.SucceededRetentionDays,
    client.HookOutboxOptions.DeadRetentionDays,
    client.HookOutboxOptions.PurgeBatchSize); // TTL 清理 Succeeded/Dead
```

手动 drain（无后台循环时）：

```csharp
new HookOutboxWorker(client).ProcessPending();
// 或
client.CapabilityDispatcher.DispatchPendingOutbox(kit, limit: 50, maxAttempts: 5);
```

### `HookOutboxOptions` 常用字段

| 属性 | 默认 | 说明 |
|------|------|------|
| `MaxAttempts` | 5 | 超过进 Dead |
| `BatchSize` | 50 | 单轮认领上限 |
| `PollInterval` | 5s | Drain 间隔 |
| `LeaseSeconds` | 120 | 认领租约 |
| `ProcessingStaleSeconds` | 300 | 无有效 lease 的 Processing 回收 |
| `SucceededRetentionDays` / `DeadRetentionDays` | 7 / 30 | TTL；≤0 不清理 |

---

## 七、同步 vs 异步（生产建议）

| 模式 | 配置 | 行为 |
|------|------|------|
| 全同步偏演示 | Hook `Mode=Sync`；不启 Drain | Gate + Sync Hook 在请求线程；Notifier 仍入 Outbox，**不启 Drain 则消息堆积不发** |
| 生产推荐 | 短 Sync 回写 + 重活 AsyncOutbox + `UseHookOutboxDrain(autoStart: true)` | 审批接口稳定；推送/外部调用可重试、可死信复活 |

Gate **始终 Sync**，忽略 `Mode`。

---

## 八、触发时机清单

### Gate：`FlowOperation`（`ctx.Operation`）

引擎在以下命令路径会 `TryGate`（落库前）：

`Start` · `Run` · `Withdraw` · `SendBack` · `Resend` · `Revise` · `Reverse` · `Reject` · `Close` · `Jump` · `SignForward` · `Transfer` · `RemoveAssignee` · `TakeOn` · `ChangeAssignee` · `AddAssignee` · `AddAssist` · `AddInform` · `Urge` · `Delegate` · `Consult` · `Acknowledge` · `RecallConsult` · `Suspend` · `Resume` · `Cancel` · `Discard` · `Terminate`

Gate 构建上下文时 `EventType = OnValidating`。子流程启动同样走 `Start` Gate；Reject 回到校验拒绝通道。`VoteSubmit` 与 Approve 同等走 `Run`。抄送不进办理条 Gate；Hook 上下文 `Operation` 填 `Copyto`。RunAuto 跳过 Gate。

### Hook：须订阅的成功事件（`Events`）

活动 Hook 的 `Operation` 填真实办理动词。活动 `ActivityCode` 定位不到留空。

| 操作 | 成功事件（节选） |
|------|------------------|
| 发起 | `OnProcessStarted` |
| 继续/同意 | `OnProcessContinued` |
| 撤回 | `OnProcessWithdrawn` |
| 退回 | `OnProcessSendBacked` |
| 再发送 | `OnProcessResent` |
| 修订 | `OnProcessRevised` |
| 返签等 | `OnProcessReversed` |
| 拒绝 | `OnProcessRejected` |
| 关闭 | `OnProcessClosed` |
| 跳转 | `OnProcessJumped` |
| 加签 | `OnProcessSignForwarded` |
| 转办 | `OnProcessTransferred` |
| 办理人族 | `OnAssigneeRemoved` / `OnAssigneeTakeOn` / `OnAssigneeChanged` / `OnAssigneeAdded` / `OnAssistAdded` / `OnInformAdded` |
| 催办 / 委派 / 沟通 | `OnProcessUrged` / `OnProcessDelegated` / `OnProcessConsulted` / `OnTaskAcknowledged` / `OnConsultRecalled` |
| 挂起 / 恢复 / 取消 / 作废 / 终止 | `OnProcessSuspended` / `OnProcessResumed` / `OnProcessCanceled` / `OnProcessDiscarded` / `OnProcessTerminated` |
| 待办生命周期 | `OnTaskCreated` / `OnTaskReopened` / `OnTaskCompleted` / `OnTaskCancelled` / `OnTaskEntrusted` / `OnTaskUrged`（`FireTaskLifecycle`） |
| 重开待办 | `OnTaskReopened`（前加签尽席、委派交回）。只订 `OnTaskCreated` 收不到重开 |
| 活动 | `OnActivityCreated` / `Ready` / `Executing` / `Executed` / `Completed`。`Operation` 填真实办理动词 |
| 抄送 | `OnCopytoCreated`。`Operation` = `Copyto`。独立于待办 Notifier |
| 空转枚举 | `*ing`、`OnProcessRunning`、`OnSuccess` / `OnError` / `OnWarning` 保留，永不点火 |

在 `Handle` 内用 `ctx.EventType` / `ctx.Operation` 做分支过滤。

### Hook：事务生命周期（信封外，须 Sync）

| 事件 | 时机 | 说明 |
|------|------|------|
| `OnTransactionCommitted` | `commit` 成功之后 | BestEffort；`ctx.Kit == null`；异常不改已返回 Success |
| `OnTransactionFailed` | 异常，或 `Status != Success`（含 Gate Reject） | BestEffort；不吞原异常、不改原结果 |

```csharp
b.AddHook(new AuditAfterCommitHook(), o =>
{
    o.Events = new[] { EventFireTypeEnum.OnTransactionCommitted };
    o.Mode = HookMode.Sync; // 必须；AsyncOutbox 会被跳过并 Warning
});
b.AddHook(new AuditTxFailedHook(), o =>
{
    o.Events = new[] { EventFireTypeEnum.OnTransactionFailed };
    o.Mode = HookMode.Sync;
});
```

强一致业务回写仍用同事务 Sync（如 `OnProcessCompleted`），**不要**挪到 `OnTransactionCommitted`。

### Notifier：`TaskNotifyKind`

`Created` · `Completed` · `Cancelled` · `Entrusted` · `Urged` · `Reopened`

Notifier 另有 `OperatorId` / `OperatorName` / `CounterpartId` / `CounterpartName` / `SourceOperation`。对方按动词显式填写。

---

## 九、上下文字段速查

### `FlowHookContext`

`BizChannel` · `BizPK` · `ProcessId` · `ProcessCode` · `Version` · `ProcessInstanceId` · `ActivityId` · `ActivityCode` · `ActivityInstanceId` · `TaskId` · `SignId` · `SignName` · `Operation` · `EventType` · `Kit` · `TargetActivityIds` · `TargetUserIds` · `TargetUserNames` · `SignForwardType` · `RejectMode` · `Opinion`

`SignId` 是办理人。`ActivityCode` 定位得到才填；定位不到留空。上下文**没有** `CurrentAssigneeUserIds` / `ProgressHint`；待办人与进度请按 `BizPK` 或实例 Id 查业务库 / 流程读模型。

AsyncOutbox 回放时 `Kit` 为空；`SignId` / `Operation` 仍是入队快照。

事务生命周期另有（`JsonIgnore`）：`FailureException` · `ExecutedStatus` · `FailureMessage`（Committed/Failed 时 `Kit` 恒空）。

### `TaskNotifyContext`

同上业务键 + `TaskId`（非空）+ `Kind`（`TaskNotifyKind`）+ `OperatorId` / `OperatorName` / `CounterpartId` / `CounterpartName` / `SourceOperation`。

**现状没有**：TenantId、流程变量字典、流转前后快照、统一 TraceId、独立 GateRecord/HookRecord。链路排查以实例 Id + Outbox `Id`/`HandlerName`/`LastError` + metrics 为主。

---

## 十、按流程 / 节点过滤（已内置）

全部写在 `HookRegistrationOptions`：

```csharp
o.Match = HookMatch.Whitelist;           // 默认
o.ProcessCodes = new[] { "EXPENSE" };    // 或 ProcessIds
o.ActivityCodes = new[] { "N2" };      // 空 = 不限节点。名单非空且 ActivityCode 为空则不命中
o.Events = new[] { EventFireTypeEnum.OnProcessContinued }; // Hook 必填才命中
o.TaskKinds = new[] { TaskNotifyKind.Created };            // Notifier 必填才命中
o.Order = 10;
o.Mode = HookMode.Sync;                  // 仅 Hook 有意义
```

- `Match = All`：忽略流程白名单。  
- `Whitelist` 且未配任何 ProcessCode/Id：**永不命中**（常见踩坑）。

---

## 十一、排查与观测

| 手段 | 说明 |
|------|------|
| `WfExecutedResult.IsValidationReject()` | Gate 业务拒绝 |
| `sf_hook_outbox` | Async 队列、重试、死信 |
| `HookOutboxManager` | 查询 Dead、批量复活、按状态计数、TTL 清理 |
| `IFlowCapabilityMetrics` | GateReject / SyncHook / OutboxEnqueue / Succeeded / Failed / Dead / NotifierDispatch 等 |
| `FlowSyncHookTimeoutException` | Sync Hook 超时 |

尚无独立 Gate/Hook 执行日志表；需要审计时在业务 Handler 内自写，或消费 metrics。

---

## 十二、常见踩坑

1. **Gate 打远程接口** → 第三方超时直接卡审批；推送一律 Notifier + Outbox。  
2. **以为 Hook 失败永不影响流程** → 仅 AsyncOutbox 如此；Sync 异常/超时会回滚。  
3. **Whitelist 未配 ProcessCodes** 或 Hook 未配 `Events` / Notifier 未配 `TaskKinds` → 「注册了从不执行」。  
4. **开启 Notifier 却未 `UseHookOutboxDrain`** → Outbox 只堆积不消费。  
5. **`TaskNotifyChannelBase` 默认不抛** → Outbox 会当成成功；要重试请 `RethrowFailures = true`。  
6. **消费端无幂等** → at-least-once 会重复推送/重复写业务。  
7. **把选人写进 Gate** → 选人走 Assignee 管道。  
8. **强依赖多个 Hook 的相对顺序** → 可用 `Order`，但仍建议业务幂等、避免隐式顺序耦合。  
9. **Drain 间隔过小 + 大批量** → 默认 5s/50 条可按库压调大 `PollInterval`、控制 `BatchSize`。  
10. **在 Notifier 写复杂业务回写** → 回写放 Hook；Notifier 只组装并发送。

---

## 十三、与旧 Subscribe / 单一回调模型的差异

| | `WorkflowService.Subscribe` | Gate / Hook / Notifier |
|--|----------------------------|-------------------------|
| 生命周期 | 单次 `FlowCommandContext` | `SailClient` 级，启动注册 |
| 发送前拒绝 | 弱（易与异常混淆） | Gate + `HookResult` → 结构化 `WfExecutedResult` |
| 过滤 | 无 | Process / Activity / Events / TaskKinds |
| 可靠补调 | 无 | `sf_hook_outbox` + Drain + 死信复活 |
| 去留 | **保留兼容** | 新业务优先本体系 |

相对「单一批回调、前后混用、无内置重试」的旧式模型：SailFlow 将拦截、业务、通知、可靠投递拆开，并落库补调，更适合高并发 OA。

---

## 附录 A · 关键真实 API 索引

| 用途 | API |
|------|-----|
| 总包 | `UseFlowAspects` |
| Gate | `AddGate` / **`AddGate<T>`**（`new()` 糖） / `addGate` |
| Hook | `AddHook` / **`AddHook<T>`** / `addHook` |
| Notifier | `AddNotifier` / **`AddNotifier<T>`** / `addNotifier` |
| 默认邮件 | `UseDefaultTaskMail` / `UseBizTaskMail` |
| Outbox Drain | `UseHookOutboxDrain` / `UseBizHookOutboxDrain` |
| 结果 | `HookResult` · `WfExecutedResult.ApplyGateReject` · `IsValidationReject` |
| 运维 | `HookOutboxManager` · `HookOutboxWorker` · `HookOutboxDrainLoop` |
| 选项 | `HookRegistrationOptions` · `HookOutboxOptions` · `FlowCapabilityOptions` |

## 附录 B · 可续写专题

若需要可再补文档或示例工程：

- **A.** 最小可运行控制台：DI 注册 → Start/Run → Gate Reject → Sync Hook 回写 → 邮件/HTTP Notifier + Drain  
- **B.** `sf_hook_outbox` 建表 / 索引 SQL（亦可由 Schema 初始化创建）  
- **C.** 多租户或按业务线拆分多个 Notifier 的宿主拼装样例  

---

*钩子契约以 [专题-钩子回调契约.md](../sail/theme/专题-钩子回调契约.md)、本文与 `src/core/pure/engine/src/Plugin/Hooks`、`WorkflowService.ProcessExecution` 为准。*
