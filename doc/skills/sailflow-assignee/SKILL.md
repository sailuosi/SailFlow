---
name: sailflow-assignee
description: >-
  Extends sailflow assignee pipeline in hosts: UseAssign, IAssigneeResolver,
  filters, empty actions, Leave judges, org lookups, preselect. Use when configuring
  who handles a task, deptBoss/role resolve, empty-assignee policy, or org master-data
  adapters for sailflow.
---

# sailflow · 待办人管道

算人在 **Assignee 管道**，不在 Gate。宿主负责组织主数据具化；引擎提供 Type 插槽与 Filter/Empty/Leave。

## 挂载

```csharp
builder
    .UseBizAssignees()   // 内置 Resolve + 样例
    // 或细粒度：
    .UseAssign(a =>
    {
        a.AddResolver<MyDeptBossResolver>();
        a.AddFilter<DedupUsersFilter>(o => o.Order = 0);
        a.AddEmptyAction<MySkipEmptyAction>();
        a.AddLeaveJudge<MyCaptainLeaveJudge>();
        // a.UseAutoApproveJob(...);  // 与宿主 Job 勿双开
    });

// Build 后覆盖 Lookup（组织）
client.UseHostOrgLookups(configuration);
```

## 时刻

| 时刻 | 职责 | 契约 |
|------|------|------|
| A Resolve | 按 BPMN `ConfigPair.Type` 算人 | `IAssigneeResolver` |
| A′ Filter | 有人后置（去重/同人/锚点） | `IAssigneeResolveFilter` |
| Empty | 空集处置（reject/skip/admin…） | `IAssigneeEmptyAction` |
| B Leave | 能否流出节点 | `IActivityLeaveJudge` |

内置 Type 含：`Specific` / `FixedUsers` / `RoleGroup` / `ProcessRelative` / `AnyMan` / `UnitMap` / `JobRelative` / `BusinessCallback` / `Expression` / `Fallback` 等（见 `doc/sail/目录-扩展插件.md`）。

`selectModel`：`Fixed` | `Pick` | `Preselect`（与 Scope Type 正交）。

## 实现骨干

```csharp
public class MyDeptBossResolver : IAssigneeResolver
{
    public virtual string Type => "deptBoss"; // 对齐 BPMN ConfigPair.Type
    public virtual PerformerList Resolve(AssigneeResolveContext ctx)
    {
        var list = new PerformerList();
        // 读 ctx.Config.Params；查宿主组织表
        return list;
    }
}

public sealed class MySkipEmptyAction : IAssigneeEmptyAction
{
    public string Key => "skip";
    public EmptyActionResult Handle(AssigneeFilterContext ctx)
        => new() { Performers = new PerformerList() };
        // 或 EmptyActionResult.Reject();
}
```

红线：Filter / Resolver 内**禁止嵌套 `RunProcess`**；自动过靠锚点 + Job，不在 Mediator 内嵌套推进。

## 组织主数据（宿主）

```text
baseHub 契约 IDeptService / IResourceService
  → 宿主 UseHostOrgResource（注入 Locator）
Assignee Lookup（UnitMap / RoleGroup / deptBoss…）
  → 宿主 UseHostOrgLookups（Build 后或能力包）
```

**禁止**在 `sailflow.resource` / pure 写死 `sys_user` SQL。决策：依赖哪张业务主数据表 → 宿主具化。

## 预选

发起时指定后续节点办理人：预选表 + `PreselectAssigneeResolver`（宿主 `UsePreselectAssignees`）。见 `doc/helps/指南-待办人预选场景.md`、`doc/sail/OA/专题-超前选人.md`。

## ReasonCode（产品要处理）

常见：`AssigneeConfigMissing` · `AssigneeEmpty` · `ProcessAdminNotConfigured` · `AssignEmptyUsersMissing` · Leave / AutoApprove 相关码。空人默认拒绝是产品策略，SignTogether 禁止零人自动过。

## 深链

- `doc/sail/特性说明-待办人管道.md`
- `doc/sail/最佳实践-宿主能力包UseXxx.md` §9.2
- 宿主策略图：`sleveen-admin/doc/sailflow-assignee-strategy-map.md`
