---
name: sailflow-red-lines
description: >-
  Enforces sailflow host integration red lines and review checklist: layering,
  UseXxx, Sync Kit, no nested RunProcess in filters, FormBiz vs engine commands.
  Use when reviewing host sailflow PRs, finishing an integration task, or debugging
  architectural smell in workflow hosting code.
---

# sailflow · 宿主红线与 Review

改完宿主流程代码后走本清单。冲突时以 `doc/sail/` 基线为准，先改准则或记例外再改实现。

## 分层红线

- [ ] 未把 SysUser / 组织 / 客户域 SQL 写进 pure / 引擎 resource 默认实现
- [ ] 宿主只引用向下依赖（biz → ext → pure）；无反向引用引擎改语义
- [ ] 业务实体在宿主；流程侧仅契约 + `UseXxx`
- [ ] 未用其它引擎合同（NFlow Pure HTTP、Flowable 等）替换本引擎调度

## 组合根 / UseXxx

- [ ] 新能力有独立 `UseXxx`；`HostSetup` 无大段 `if` + `addHook`
- [ ] 配置开关在扩展内；关闭无建表 / 无 Drain / 无 Handler
- [ ] 需 `SailClient` 的注册在 PostBuild（或 ConfigureClient）
- [ ] 未在扩展内调用 `Build()`

## 命令与办理

- [ ] 发起/办理走 `CreateRunBuilder` / `WorkflowService.*Process`
- [ ] 产品按钮经 OperationHandler / 办理壳，业务不直接 Complete 内部任务
- [ ] Gate Reject 映射为校验拒绝，不当事故异常
- [ ] 转办 ≠ 委派 ≠ 退回 ≠ 驳回（语义未混用）
- [ ] Leave（会签/或签）未当成按钮实现

## 事件与一致性

- [ ] 强一致 Status 回写：Sync Hook + **同库 `ctx.Kit`**
- [ ] Sync Hook 未另开同库连接
- [ ] 待办推送用 Notifier + Drain；未塞复杂回写
- [ ] Async 路径已 `UseBizJson` + Drain；Reliable Notifier 失败会抛出
- [ ] 抄送未塞进待办 Notifier

## 算人

- [ ] Resolver/Filter 内无嵌套 `RunProcess`
- [ ] 自动过靠锚点 Job，未在 Mediator 内嵌套推进
- [ ] 组织 Lookup 在宿主覆盖；BPMN Type 与 Resolver.Type 对齐
- [ ] SignTogether 等场景未做零人自动过

## 业务门面

- [ ] FormCode / BizChannel 一致且唯一登记
- [ ] OnFinish（到 End）与 OnAborted（未到 End）未混用
- [ ] OnConsent 未写终态 Status
- [ ] DIY Handler 未进 pure

## 常见反模式 → 正模式

| 反模式 | 正模式 |
|--------|--------|
| `Build()` 后手写 addNotifier + 外层 if | `UseXxx` 内开关 + PostBuild |
| Hook 里 `new SqlConnection` 改同库 | `ctx.Kit` 同事务 |
| Notifier 更新业务 Status | Sync Hook / ApprovalBusiness |
| Filter 里调 Run 自动过 | 锚点 + Host Job |
| 引擎包内写死部门长 SQL | 宿主 Lookup / Resource |
| 办理页直接改 Task 表状态 | `Run` / `Reject` / … 命令 |
| 只引用包不 UseXxx 期望开箱全开 | 显式 `UseBiz*` / `UseAssign` |

## 建议 Review 输出格式

```text
红线：通过 | 阻断（列项）
风险：…
建议：先改准则 / 直接改代码 / 记例外（说明）
```

## 深链

- `doc/sail/架构设计-项目依赖与分层.md` §2.5
- `doc/sail/最佳实践-宿主能力包UseXxx.md` §8
- `doc/sail/特性说明-引擎能力基线.md`
- 总入口：[sailflow-host](../sailflow-host/SKILL.md)
