---
name: sailflow-bootstrap
description: >-
  Bootstraps sailflow in a host: NuGet sailflow.biz, SailClientBuilder, UseDatabase,
  Schema, DI for WorkflowService, minimal Start/Todo path. Use when creating a new
  host, wiring Program.cs/HostSetup, fixing SailClient Build, or asking how to
  install sailflow packages.
---

# sailflow · 宿主启动接线

把引擎接到可 `Start` / 查待办的最小闭环。

## 1. 包选型

| 包 | 何时用 |
|----|--------|
| **sailflow.biz** | 默认宿主入口（推荐） |
| sailflow.ext | 只要可选实现层、自组组合根时 |
| sailflow.pure | 只要骨架、无重依赖时 |

```bash
dotnet add package sailflow.biz --version 1.0.7 --source ./release
```

叶子工程（`sailflow.engine` 等）**不单独发包**。说明见 `packfile/readme.md`。

依赖方向：`Host → biz → ext → pure → mooSQL`。禁止 Host 反向改 pure 语义。

## 2. 最小 Builder

```csharp
using sailflow.biz.Hosting;
using sailflow.hosting;
using sailflow.service;

services.AddSingleton(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var db = /* 宿主 DBInstance 工厂 */;

    return SailConfigBizExtensions.CreateBuilder(configuration)
        .UseDatabase(db)
        .UseBizAssignees()
        .UseBizRuntimeDefaults()   // LINQ 条件、内置 Action、发号等
        .ConfigureServices(s =>
        {
            s.UseSchema(ensure => { /* 引擎表 / 种子 */ });
            s.UseForm();           // 需要表单元数据时
            // s.UseResource(hostImpl); 或宿主自有 UseOrgResource
        })
        .Build();
});

services.AddSingleton<IWorkflowService>(sp =>
    new WorkflowService(sp.GetRequiredService<SailClient>()));
```

对照可运行代码：`samples/demos/miniapi/backend/Hosting/SailHost.cs`。

## 3. 必挂 vs 按需

| 能力 | 建议 |
|------|------|
| `UseDatabase` | **必挂** |
| `UseBizAssignees` / `UseAssign` | 有人任务则挂 |
| `UseBizRuntimeDefaults` | 有连线条件 / 内置 Action 则挂 |
| `UseBizJson` | AsyncOutbox / Drain 依赖 JSON 时 |
| `UseHookOutboxDrain` | 有 Async Hook / Notifier 时 |
| `UseBizRules` / `UseBizAction` / `UseBizMsg` / `UseBizAI` | 产品需要再开 |
| `UseFlowAspects` | 有 Gate/Hook/Notifier 时 |
| `UseNextStepRoute` | 自定义 Prepare/Filter 时（Evaluator 常随 RuntimeDefaults） |

**只引用程序集不 `UseXxx`，插槽仍为空**——刻意行为。

## 4. DI 寿命

| 对象 | 建议 |
|------|------|
| `SailClient` | **Singleton**（应用级 A） |
| `IWorkflowService` | Singleton 或每次 `new WorkflowService(client)`（H · 无状态） |
| FormBiz / Operation Handler | **Scoped**（请求级） |
| Gate/Hook/Notifier 实例 | 随 Builder 注册；依赖 client 的放 PostBuild |

## 5. Schema 与库

- 引擎表经宿主 `UseSchema` / 迁移维护；勿假定「引用包即建表」
- 从 1.0.6 升到 1.0.7：SQL Server 执行 `doc/sail/sql/2026-12-29-1.0.6-to-1.0.7.sql`；OA 样例也可 `/dev/dbinit.html` 对 sail 域增量补表补列。勿在请求路径自动 DDL。
- 业务库与引擎库可同可分；Sync Hook 强一致回写须**同事务 Kit**，禁止 Hook 内另开同库连接（尤其 SQLite）
- 连接与方言走 mooSQL / 宿主 `DBInstance` 工厂

## 6. 冒烟清单

```text
1. EnsureSchema
2. 导入或 Save 一份 BPMN（fixtures 或设计器）
3. CreateRunBuilder → UseProcess → Start
4. QueryReadyTasks → OnTask → Run / Reject
```

API 对照：`samples/demos/miniapi/README.md` 冒烟 curl。

## 7. 常见启动失败

| 症状 | 处理 |
|------|------|
| 条件求值抛未配置 Evaluator | 挂 `UseBizRuntimeDefaults` |
| Storage / Ids not mounted | 挂 `UseSailData` / RuntimeDefaults |
| Drain DependsOn Json | 先 `UseBizJson` 再 Drain |
| 组织查人空 | 宿主挂 Lookup / `IResourceService`，见 assignee 技能 |

## 深链

- `doc/sail/业务管道特性设计.md`
- `doc/sail/架构设计-项目依赖与分层.md`
- `doc/helps/指南-样例工程布局.md`
