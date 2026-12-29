---
name: sailflow-host
description: >-
  Orchestrates sailflow host-project integration: NuGet/DI, UseXxx packs, Start/Run
  OA verbs, Gate/Hook/Notifier, assignees, biz forms, next-step routes. Use when a
  host app adds or changes sailflow wiring, workflow start/approve pages, process
  hooks, todo push, or when the user mentions SailClient, UseBiz*, WorkflowService,
  FormBiz, or sailflow hosting.
---

# sailflow · 宿主接入总入口

在**宿主项目**接入或改造 sailflow 时，先读本技能，再按任务下钻子技能。引擎规范正本在 `doc/sail/`；本包只给可执行步骤。

## 分层心智（不可破）

```text
Host（HTTP / 产品表 / 鉴权 / 办理条）
  → sailflow.biz（UseBiz* 组合根）
    → sailflow.ext（可选实现 + 重依赖）
      → sailflow.pure（引擎骨架 + 契约）
        → mooSQL
```

- 宿主引用推荐入口包：`sailflow.biz`（1.0.7 本地包；至少 1.0.0+）
- 业务实体 / 组织主数据**下沉宿主**；流程侧只留契约 + `UseXxx` 插槽
- 办理走 `WorkflowService` / `CreateRunBuilder`；**禁止**业务代码直接改引擎调度内核

## 任务路由

| 用户意图 | 读哪个技能 |
|----------|------------|
| 从零挂引擎 / Program DI / Schema | [sailflow-bootstrap](../sailflow-bootstrap/SKILL.md) |
| 新增可开关能力（Hook/推送/组织） | [sailflow-capability-pack](../sailflow-capability-pack/SKILL.md) |
| 发起、通过、驳回、转办等动词 | [sailflow-runtime-commands](../sailflow-runtime-commands/SKILL.md) |
| 校验闸门、回写、待办通知、Outbox | [sailflow-events](../sailflow-events/SKILL.md) |
| 算人、空人、同人、Leave、Lookup | [sailflow-assignee](../sailflow-assignee/SKILL.md) |
| 业务单挂审批、Status 回写、FormCode | [sailflow-biz-form](../sailflow-biz-form/SKILL.md) |
| 分支条件、下一跳候选裁剪 | [sailflow-next-step](../sailflow-next-step/SKILL.md) |
| Review / 红线 / 反模式 | [sailflow-red-lines](../sailflow-red-lines/SKILL.md) |

并行任务可多读；改代码前至少过一遍 red-lines。

## 标准接入顺序

```text
1. 引用 sailflow.biz → UseDatabase + UseBiz* 最小集 → Build SailClient
2. 注册 IWorkflowService / 查询门面（如 WorkflowQueryService）
3. Schema / 种子（宿主 UseSchema 或自有迁移）
4. 业务：FormBiz / ApprovalBusiness + 发起 API
5. 办理：按钮码表 → OperationHandler → *Process（勿绕过壳）
6. 副作用：Gate（前）/ Sync Hook（强一致）/ Notifier+Drain（旁路）
7. 组织：IResourceService / Assignee Lookup 宿主具化
8. 联调：samples/demos/miniapi 冒烟路径对照
```

## 组合根长什么样（目标形态）

```csharp
var client = SailConfigBizExtensions.CreateBuilder(configuration)
    .UseBizJson()
    .UseBizAssignees()
    .UseBizRuntimeDefaults()
    .UseNextStepRoute(r => { /* Prepare / Filter */ })
    .UseFlowAspects(b => { /* Gate / Hook */ })
    .UseMyHostCapability(sp)          // 开关内聚在扩展内
    .ConfigureServices(s =>
    {
        s.UseDatabase(dbFactory);
        s.UseSchema(...);
        s.UseForm();
        // 组织具化：宿主 UseXxx，勿锁死引擎 UseResource SQL
    })
    .Build();

services.AddSingleton(client);
services.AddSingleton<IWorkflowService>(_ => new WorkflowService(client));
```

反例：`Build()` 后大段 `if (enabled) { client.addHook... }`；把 SysUser SQL 写进 pure。

## 权威对照

| 主题 | 文档 |
|------|------|
| 能力基线 | `doc/sail/特性说明-引擎能力基线.md` |
| UseXxx | `doc/sail/最佳实践-宿主能力包UseXxx.md` |
| 分层 | `doc/sail/架构设计-项目依赖与分层.md` |
| 事件教程 | `doc/helps/教程-事件体系Gate-Hook-Notifier-Outbox.md` |
| 极简样例 | `samples/demos/miniapi` |
| 产品宿主落点 | 仓外 `sleveen-admin/doc/sailflow-*.md` |

## 完成定义（Definition of Done）

- [ ] 组合根只有链式 `Use*`，无散落注册逻辑
- [ ] 组织 / 业务表实现在宿主，未污染 pure
- [ ] 发起与办理走 `RunBuilder` / `WorkflowService`，结果看 `WfExecutedResult`
- [ ] 强一致回写用 Sync Hook + 同库 `Kit`；推送走 Notifier + Drain
- [ ] 过一遍 [sailflow-red-lines](../sailflow-red-lines/SKILL.md)
