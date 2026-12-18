# 审计 · 第 3 轮 · Bugbot + Security Review（漏洞 / 越权 / 脏写）（2026-12-18）

> 只读审计。范围：`sailflow/src`（侧重 `src/core/pure/{engine,runtime,join,assignee}` + `src/core/ext/data` Storage + 命令/生命周期入口）。  
> **口径**：可导致越权、脏写、语义错误、设计与实现冲突、前后不一致；**不计**纯功能缺口 / 产品 backlog。  
> **方法**：Cursor **Bugbot** + **Security Review**（`Diff: branch changes`）并行；与首轮/第二轮/`开放余量`交叉去重。  
> **与前轮关系**：首轮 + 第二轮 P0/明确 P1 **已归档** → [`done/`](./done/)；开放余量仍开项见 [审计-引擎开放余量-P1后置与P2-2026-12-17.md](./审计-引擎开放余量-P1后置与P2-2026-12-17.md)。本轮**不重复记债**，仅列新发现与已知确认。  
> **不替代**专题正文；条目需决策后再进修复 PR 或 `doc/sail` 订正。

## 1. 结论摘要

| 分区 | 态势 |
|------|------|
| 首轮 / 第二轮已落地项 | **不记新债**；抽查口径延续 |
| 开放余量 P1-N14/N15 · P2-R1-3/5/8 | **仍开**（本轮确认未恶化） |
| **P0 · 越权 / 步骤复活** | **新开** · §4 · R3-1 / R3-2 / R3-3 |
| **P1 · 身份伪造 / 闸不一致 / CAS 旁路** | **新开** · §5 · R3-4 / R3-5 / R3-6 / R3-7 |
| P3 卫生 | 前轮已清；本轮无新增卫生项 |

一句话：**生命周期与 RejectTerminate 属主闸缺口 + 已阅复活任务为最高优先；意见墙/Inform 闸与旁关 CAS 为中优先。**

**来源子代理：** [Bugbot](e4fc63a2-b690-4eef-9648-055c113504d9) · [Security Review](b47d9fa1-2a72-4886-8763-f47a512c8b45)

---

## 2. 范围与方法

| 层 | 路径 |
|----|------|
| 引擎核心 | `src/core/pure/engine/src/{Lanes,Common,Business,Core,…}` |
| 运行时 Manager | `src/core/pure/runtime/src/Manager/{Task,ProcessInstance,ActivityInstance,TransitionInstance}Manager.cs` |
| 存储 | `src/core/ext/data/src/Storage/DefaultTaskStorage.cs` 等 |
| 对照 | `doc/sail` · 前两轮审计 · [开放余量](./审计-引擎开放余量-P1后置与P2-2026-12-17.md) |

方法：branch changes 上 Bugbot（逻辑/脏写）+ Security Review（越权/信任边界）→ 人工合并去重 → 锚点复核。

---

## 3. 已知开放（本轮确认 · 不记新债）

| ID | 项 | 说明 |
|----|----|------|
| P1-N14 | `AcceptToPool` 提交后失败仅日志 | 批通知静默未入池；策略未拍板 |
| P1-N15 | Outbox 反序列化身份可信边界 | `SignId`/`Operation` 原样回放；契约待书面化 |
| P2-R1-3 | Drain 与 MarkSucceeded 非同事务 | 至少一次重投；依赖幂等 Notifier |
| P2-R1-5 | `CloseProxyChainOpenTasks` 链判定偏宽 | 同活动异常双待办可旁关同伴 |
| P2-R1-8 | Outbox 载荷与 Newtonsoft / Kit | 入队须清 Kit；缺统一 sanitizer |

全文见 [开放余量](./审计-引擎开放余量-P1后置与P2-2026-12-17.md)。

---

## 4. P0 · 新发现（优先修）

### P0-R3-1 · `SetTaskRead` 可复活已结束任务与活动

| 项 | 内容 |
|----|------|
| **位置** | `TaskManager.SetTaskRead` ~508；`ApplyMarkRead`；`SetTaskState` → `DefaultTaskStorage.UpdateState` ~84；`ActivityInstanceManager.Read` |
| **证据** | `UpdateState` **无** Waiting/Reading 谓词；任意态任务可被写成 `Reading`；活动 `Read` 无期望态即可抬回 `Running`。无 `SignId`/`TaskOwnershipGuard`。R12 Inform Keep 等场景下节点已结束后仍可能留打开阅知席，再 MarkRead 可把已完活动翻回 Running，`GetRunningNode` / 二次 `Run` 语义混乱 |
| **影响** | 知 `TaskId` 即可脏写任务态；步骤「复活」→ 二次办理 / 运行节点歧义 |
| **建议** | ① 仅 Waiting→Reading（或已 Reading 幂等）；CAS0 失败；② 活动 Read 要求 Ready/Running 或显式允许态；③ 办理路径补属主闸（或只允许本人阅） |

### P0-R3-2 · `RejectMode=Terminate` 无 `TaskOwnershipGuard`

| 项 | 内容 |
|----|------|
| **位置** | `RejectLane.ExecuteTerminateAsReject` ~66–96；随后 `TerminateLane` |
| **证据** | 非 AdminOps 仅要求 `TaskId` + `AssigneeRoleGuard`（Host）+ `ConsultPendingGuard`；**不**调用 `TaskOwnershipGuard.TryAllowMineOrAdmin`。知任意 Host 席 `TaskId` + `ProcessInstanceId` 即可走驳回终止整实例。对照：Run/Jump/普通 Reject 办理链在 Runtime 工厂侧有属主闸 |
| **影响** | 越权终止他人流程（仅需 Host 任务 id，不必是本人签收人） |
| **建议** | Terminate-as-Reject 与办理动词对齐：强制 `TaskOwnershipGuard`；AdminOps 仍走运维入口选型 |

### P0-R3-3 · 生命周期 Lane 无属主 / AdminOps 硬闸

| 项 | 内容 |
|----|------|
| **位置** | `LifecycleLaneBase.Execute` ~50（Gate 可选）；`SuspendLane` / `ResumeLane` / `CancelLane` / `TerminateLane` / `DiscardLane`；`ProcessInstanceManager.Cancel`/`Terminate`/`Discard` |
| **证据** | 生命周期族默认不 Fire 任务生命周期；`TryGate` 无注册门时放行。Suspend 可按任意 `TaskId` 挂起整实例；Cancel/Terminate/Discard 按 PI 或 BizPK+ProcessId+Version 变异。引擎内无 `TaskOwnershipGuard`、无「必须 AdminOps」断言——授权完全依赖宿主是否只把这些 Lane 绑到运维 API |
| **影响** | 若宿主误把 Lifecycle 暴露给普通办理客户端，或内部直调 Context，即可挂起/取消/终止/废弃他人实例 |
| **建议** | ① 引擎内 Lifecycle 默认要求 `AdminOps=true`（或等价 Manage 投影）；② 宿主禁止普通办理 API 直绑；③ 文档升格为硬契约（与首轮 AdminOps HTTP 口径一致） |

---

## 5. P1 · 新发现

### P1-R3-4 · 意见墙：客户端可伪造 `sail.authVerified` / `sail.trackSource`

| 项 | 内容 |
|----|------|
| **位置** | `TransitionInstanceManager` 轨落库 ~138–161；`TrackContextKeys.AuthVerified` / `TrackSource`；`ToTaskContext` 透传 DynamicVariables/Conditions |
| **证据** | `authVerified` 为 `1`/`true`/`yes` 即落 `AuthVerified=1`；非 `User` 的 Source 把 `CreatedUserName` 改成「系统」 |
| **影响** | 普通办理请求可伪造二次认证戳与系统代办归因，污染审计墙 |
| **建议** | 宿主/投影层剥离或仅服务端写入；引擎侧忽略客户端 `sail.authVerified`/`sail.trackSource`（Job/系统路径用显式 API 或 AdminOps） |

### P1-R3-5 · Inform 禁评闸只看 `Conditions`，写路径认 `sail.comment`

| 项 | 内容 |
|----|------|
| **位置** | `AssigneeRoleGuard.HasComment` ~107；`ITaskManager.ApplyTaskEnd` / `PickComment`（`DynamicVariables["sail.comment"]` 优先）；`TaskManager.Acknowledge` 同型 Conditions 检查 |
| **证据** | 闸：`Conditions["comment"|"Comment"]`；落库/意见：优先 `sail.comment` |
| **影响** | Inform Acknowledge 带 `sail.comment` 可绕过「知会不可评」写入 `Task.Msg` / 轨 |
| **建议** | `HasComment` 与写路径同一套键（含 `sail.comment`）；单测 Inform+`sail.comment` 必须失败 |

### P1-R3-6 · `Cancel`/`Terminate` 实例态整行 Update，缺期望态 CAS

| 项 | 内容 |
|----|------|
| **位置** | `ProcessInstanceManager.Cancel` ~550；`Terminate` ~627 |
| **证据** | 内存读 Running 后整行 `Update`；`Complete`/`Suspend`/`Resume`/`Reverse` 已用带 `expectedCurrentState` 的 `UpdateState`。`InstanceExecutionLock` 仅进程内 |
| **影响** | 多机下可把已 Completed 覆盖为 Canceled/Terminated（并连带其它列） |
| **建议** | 与办理态一致：条件更新 `where ProcessState in (...)`；影响行 0 → 失败 |

### P1-R3-7 · 旁关打开待办跳过 `CasEndOpenTask`

| 项 | 内容 |
|----|------|
| **位置** | `TaskManager.CloseProxyChainOpenTasks` / `CloseOpenApproverTasksOnActivity` ~1801；`ChangeAssignees`；`RecallConsult`；`CancelOpenParticipantsOnActivity` |
| **证据** | `ApplyTaskEnd` + `Storage.Update` 全行写；无 Waiting/Reading 谓词。对照主办理路径已 `CasEndOpenTask` |
| **影响** | 并发办结与旁关互盖：`TaskState`/`EndType`/`Msg` 脏写 |
| **建议** | 旁关统一走 `CasEndOpenTask`（或等价条件更新）；CAS0 跳过并记日志 |

---

## 6. 合并对照（Bugbot × Security）

| ID | Bugbot | Security | 合并结论 |
|----|--------|----------|----------|
| P0-R3-1 | High · SetTaskRead 复活 | — | **P0** |
| P0-R3-2 | — | High · RejectTerminate 无属主 | **P0** |
| P0-R3-3 | Medium · Lifecycle 无闸 | High · Lifecycle 无属主/AdminOps | **P0**（升格：安全影响按 High） |
| P1-R3-4 | — | Medium · authVerified/trackSource | **P1** |
| P1-R3-5 | Medium · Inform sail.comment | Medium · 同左 | **P1** |
| P1-R3-6 | Medium · Cancel/Terminate 整行 Update | — | **P1** |
| P1-R3-7 | — | Medium · 旁关无 CAS | **P1** |

---

## 7. 建议推进顺序

1. **P0-R3-2 / R3-3**：属主闸 + Lifecycle AdminOps 硬契约（越权面）  
2. **P0-R3-1**：`SetTaskRead` / 活动 Read 条件更新 + 属主  
3. **P1-R3-5 / R3-4**：意见闸与墙字段信任边界  
4. **P1-R3-6 / R3-7**：实例态与旁关 CAS 对齐  
5. 继续拍板开放余量 **P1-N14 / N15**；P2-R1-* 按原序  

---

## 8. 阅读

1. 本文件 → 第 3 轮新债  
2. [开放余量](./审计-引擎开放余量-P1后置与P2-2026-12-17.md) → 仍开旧债  
3. [`done/`](./done/) → 首轮 / 第二轮 / 收口波已落地  
4. 设计：[特性说明-中国式OA审批要素](../sail/特性说明-中国式OA审批要素.md) · [专题-Task办理主体](../sail/theme/专题-Task办理主体.md) · [事务一致性-引擎篇](../sail/theme/专题-事务一致性-引擎篇.md)

修订：2026-12-18 第 3 轮 Bugbot + Security Review 合并落档。
