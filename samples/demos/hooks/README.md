# demos/hooks · 钩子与宿主扩展写法样例

程序集：`sailflow.external`（**不**进产品默认引用面）。

演示宿主如何挂载各类扩展，而不是引擎内核本身：

| 目录 | 含义 |
|------|------|
| `src/Hooks/` | Gate / Hook（如 `FinancePreSendGate`、`FinanceAggregateHook`） |
| `src/Notify/` | TaskNotifier（如 `SampleHttpTaskNotifier`） |
| `src/NextStep/` | 下一跳 Prepare / Filter |
| `src/Approval/` | 审批业务门面（`PurchaseApprovalBusiness`） |
| `src/Order/` 等 | LocalService 等外部服务示例；产品/测试宿主应 **ProjectReference** 本程序集（或自备实现），引擎按已加载类型名解析，**不再** Plugins 目录 LoadFrom |
| `src/Schema/` | 宿主建表 Demo |

契约骨架（`IExternalService` / `ExternalServiceBase`）仍在 **pure/engine**；本包只提供**可抄的宿主侧写法**。

```csharp
using sailflow.biz.Hosting;
using sailflow.external.Approval;

builder
    .AddApprovalBusiness(_ => new PurchaseApprovalBusiness(store))
    .UseApprovalBusiness();
```

讨论稿：[仿真-采购申请与审批业务门面](../../../doc/sail/talk/仿真-采购申请与审批业务门面.md)。
