---
name: sailflow-next-step
description: >-
  Configures sailflow next-step routing: UseNextStepRoute, IfCondition prepare,
  condition evaluators, candidate filters for gateway branches. Use when wiring
  line conditions, amount/dept branch logic, hiding next activities, or debugging
  next-step evaluation errors.
---

# sailflow · 下一跳与连线条件

条件求值与候选支裁剪走 **`UseNextStepRoute`**；与 Assignee Filter **边界分离**（人不在 NextStep 管道里改）。

## 前提

- 默认 LINQ Evaluator：挂 `UseBizRuntimeDefaults` / `UseSailRuntimeDefaults`
- 未配置 Evaluator 时求值**抛异常**（刻意）
- Python 等语言包另挂，不随 RuntimeDefaults 自动进条件链

## 挂载

```csharp
builder
    .UseBizRuntimeDefaults()
    .UseNextStepRoute(r =>
    {
        // Prepare：写 Conditions 袋
        r.IfCondition<SampleAmountPrepare>(o =>
        {
            o.ProcessCodes = new[] { "EXPENSE" };
        });
        r.IfCondition("amount", "0"); // 字面量糖

        // Filter：演算后裁候选（Disabled + ReasonCode）
        r.AddFilter<SamplePermissionHideBranchFilter>(o =>
        {
            o.ProcessCodes = new[] { "EXPENSE" };
        });
    });
```

运行时也可在 `RunBuilder` 上 `.IfCondition(name, value)` 覆盖/补充袋。

## Prepare / Filter 骨干

```csharp
public sealed class SampleAmountPrepare : NextStepPrepare
{
    public SampleAmountPrepare() => IfCondition("amount", "0");

    protected override void Contribute(NextStepRouteContext ctx)
    {
        if (ctx?.Conditions == null) return;
        // 读单据覆盖 ctx.Conditions["amount"]
        if (!ctx.Conditions.ContainsKey("amount"))
            ctx.Conditions["amount"] = "0";
    }
}

public sealed class SamplePermissionHideBranchFilter : INextStepFilter
{
    public bool IsMatch(NextStepRouteContext ctx) => true;

    public void Filter(NextStepRouteContext ctx, NextStepCandidateList candidates)
    {
        foreach (var c in candidates.Items)
        {
            // c.Disabled = true; c.ReasonCode = "NoPermission";
        }
    }
}
```

AndSplit 必达支会被管道 Guard 恢复——Filter 不能默默拆掉必达语义。

## 生效时机（产品口径）

- 连线条件在**求下一跳**时演算（发起首跳 / 办理离开节点）
- 条件变量来源：节点/连线配置 + Prepare + Runner `Conditions`
- 详细时机与 API：`doc/helps/教程-分支条件.md`、`教程-连线条件与后续节点演算.md`

## 与待办人边界

| 问题 | 管道 |
|------|------|
| 这条支走不走 | NextStep 条件 + Filter |
| 人是谁 | Assignee Resolve / Pick / Preselect |
| 发送前业务是否允许 | Gate |

## 深链

- `doc/sail/特性说明-下一节点过滤器.md`
- `doc/sail/OA/专题-流转分支条件.md`
- `doc/sail/最佳实践-宿主能力包UseXxx.md` §9.3
