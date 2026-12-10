---
name: sailflow-capability-pack
description: >-
  Implements sailflow host UseXxx capability packs: Builder extensions, FeaturePhase
  PostBuild, Gate/Hook/Notifier registration, config switches inside the extension.
  Use when adding host hooks, portal notifiers, org adapters, or cleaning up HostSetup
  if/else registration after Build.
---

# sailflow · 宿主能力包（UseXxx）

**一项可开关能力 = 一个 `UseXxx`。** 组合根只留链式清单。

## 命名

| 形态 | 命名 | 例子 |
|------|------|------|
| 能力包（一事一开） | `UseXxx` | `UsePortalScheduleTaskNotifier` |
| 可多次追加 | `AddXxx` | `AddHook` / `AddGate` / `AddResolver` |
| 构建后补挂 | `client.add*` / `use*` | 测试 / PostBuild 内实例化后 |
| 宿主 MS DI | `AddSail*` | `AddSailFormBiz` / `AddSailOperationHandlers` |

优先 **Builder `UseXxx`**；`client.add*` 仅补挂。

## Build 生命周期（注册落点）

```text
ConfigureServices  → UseDatabase / UseSchema / Options
Assemble SailClient
ApplyPending       → AddHook / AddNotifier pending
ConfigureClient    → Locator、Drain 绑定
PostBuild          → EnsureTables、依赖 client 的 new Xxx + add*
```

| 能力形态 | Phase |
|----------|-------|
| 无 client 依赖的 Hook | pending `AddHook` |
| 需要 `SailClient` / 建表 / DI | **PostBuild** |
| Outbox Drain | `UseHookOutboxDrain`（DependsOn Json） |

## 扩展模板

```csharp
public static class UseMyCapabilityExtensions
{
    const string FeatureName = "host.my.capability";

    public static SailClientBuilder UseMyCapability(
        this SailClientBuilder builder,
        IServiceProvider? sp = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // 开关在扩展内；关闭则 no-op（不建表、不启 Drain）
        // if (!enabled) return builder;

        builder.Services.AddFeature(new SailFeatureDescriptor
        {
            Name = FeatureName,
            Phase = SailFeaturePhase.PostBuild,
            Order = 200,
            // DependsOn = new[] { SailFeatureNames.Json },
            PostBuild = (client, _) => Register(client, sp)
        });

        return builder;
    }

    static void Register(SailClient client, IServiceProvider? sp)
    {
        // EnsureTable…
        // client.addHook / addNotifier …
    }
}
```

规则：

1. 宿主只写 `.UseMyCapability(sp)`，外层不要 `if`
2. 一事一包（调试 Hook ≠ 状态回写 ≠ 门户推送）
3. 扩展内**禁止** `Build()`
4. Feature / Hook `Name` 稳定可观测
5. 硬前置写 `DependsOn`

## 组合根目标

```csharp
var client = CreateBuilder(configuration)
    .UseBizJson()
    .UseBizAssignees()
    .UseBizRuntimeDefaults()
    .UseDebugConsoleHook()
    .UseLeaveStatusHook()                 // 或 UseApprovalBusiness*
    .UsePortalScheduleTaskNotifier(sp)    // 内含 Enabled + Drain
    .ConfigureServices(s => { /* DB / Schema / Form */ })
    .Build();

// Build 后仅保留：必须依赖已构建 client 且不宜进包的极少项
client.UseHostOrgLookups(configuration);
```

## 选型速查

| 要做的事 | 挂法 |
|----------|------|
| 发送前校验 | `AddGate` / `UseFlowAspects` |
| 推进后强一致副作用 | `AddHook` Mode=Sync |
| 可靠旁路副作用 | `AddHook` AsyncOutbox + Drain |
| 待办通知 | `AddNotifier` + Drain |
| 可丢旁路（文件日志） | `BestEffortFlowHookBase` + Sync |
| 新算人 Type | `UseAssign` → `AddResolver` |
| 业务表单生命周期 | `AddSailFormBiz` + `UseApprovalBusiness*` |
| 办理按钮 | `AddSailOperationHandlers` |

## Review 清单

- [ ] 独立 `UseXxx`，组合根无大段注册
- [ ] 开关在扩展内；关闭无副作用
- [ ] 需 client 的落在 PostBuild
- [ ] 未把宿主 HTTP / SysUser 塞进 pure
- [ ] Hook/Feature Name 稳定

## 深链

- 正本：`doc/sail/最佳实践-宿主能力包UseXxx.md`（含 §9 骨干实现）
- 插件目录：`doc/sail/目录-扩展插件.md`
- 产品落点示例：`sleveen-admin/doc/sailflow-host-capability-pack.md`
