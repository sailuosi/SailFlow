# sailflow 引擎更新日志

本文件只记录**纳入 NuGet 打包范围**的修改。三聚合包 `sailflow.pure` / `sailflow.ext` / `sailflow.biz` 共用这一份日志。

场景、单测、Demo、文档、打包说明本身等未进包的改动，记入仓库根 [`CHANGELOG.md`](../CHANGELOG.md)。

## 记录规则

- 凡改动会进入上述三包的内容，**必须**在本文件 `[Unreleased]` 下补一条，不得漏记。
- 打包范围以 `pack/sailflow.pure.Pack.csproj`、`pack/sailflow.ext.Pack.csproj`、`pack/sailflow.biz.Pack.csproj` 的叶子工程为准：
  - **pure**：`src/core/pure/` 下 basis、baseHub、AI、engine、assignee、join、runtime
  - **ext**：`src/core/ext/` 下 action、msg、bizRule、form、resource、localize、data
  - **biz**：`src/biz/` 下 host、AI、docs、query
- 同时记入：上述工程的公开契约、默认行为、打包依赖（如 `mooSQL.Ext` 版本）、以及 `pack/`、`Directory.Build.props` 中影响发包内容或版本的修改。
- **不纳入本文件**：`src/core/ext/graph`（`sailflow.graph` 不进正式三包）、`tests/`、`samples/`、`doc/`、`branding/`。
- 一条对应一次可感知的行为、缺陷、契约或依赖变化；内部重构若改变运行结果也要记。纯注释、无行为的排版可省略。
- 发版时把 `[Unreleased]` 收成带版本号和日期的一节，并与 `Directory.Build.props` 的 `VersionPrefix` 对齐。

条目写法：`- **包名 / 区域**：做了什么；对宿主或运转结果的影响。`

## [Unreleased]

## [1.0.6] - 2026-12-23

### 新增

- **sailflow.pure / 任务重开**：新增 `OnTaskReopened`。`Reopened` 不再映射 `OnTaskCreated`；只订创建事件的宿主不再收到重开。Notifier 仍用 `TaskNotifyKind.Reopened`。
- **sailflow.pure / 活动 Hook**：活动 Created / Ready / Executing / Executed / Completed 的 `Operation` 填真实办理动词。能定位刚办结待办时，Completed 补 `TaskId` / `SignId`。
- **sailflow.pure / 活动码**：`ActivityCode` 只从已知 `ActivityInstanceId` 或 `TaskId` 定位；定位不到留空，不再猜 Ready 岗或最近结束岗。配了 `ActivityCodes` 且码为空则不命中。
- **sailflow.pure / 抄送动词**：新增 `FlowOperation.Copyto`。抄送 Hook 按该动词填写。仍不进办理条 Gate，Completing 白名单不含抄送。
- **sailflow.biz / 抄送写入**：`SailCopytoService.CreateMany` 可走办理 kit；无 kit 时自开连接并自管事务，Insert 与点火同提交或同回滚。点火前按实例补 `BizChannel` / `Version` / `ProcessCode`。
- **sailflow.pure / 回调契约**：Gate 挂同事务 Kit；命令路径 `SignId` 改为办理人，无单一待办留空。上下文补目标人、`SignForwardType`、`RejectMode`、意见。新增 `OnTaskCancelled` / `OnTaskEntrusted`，任务 Hook 的 Operation 跟真实动词。Notifier 补操作人、对方、来源动词。凡实例 Completed 补发 `OnProcessCompleted`；新建活动发 `OnActivityCreated`，活动办结发 `OnActivityCompleted`。
- **sailflow.biz / 审批回写**：默认终态订 `OnProcessReversed`，门面新增 `OnReversed`。Completing 默认除 Start、Urge 外全部办理动词。Close 到 End 经 Completed 走 `OnFinish`，同一实例只收口一次。
- **sailflow.pure / 待办通知**：办理事务内多次 `FireTaskLifecycle` 先暂存，提交前按 `ProcessInstanceId` 收成 `TasksNotifyContext` 写入 Outbox；无 Scope 回落 Count=1。新增 `ITasksNotifier` / `AddTasksNotifier`；旧 `ITaskNotifier` 仍逐条 Drain。`ITaskNotifys` 继续在提交后摊平入池。
- **sailflow.pure / TaskNotifyKind**：新增 `Reopened`。同一 `TaskId` 从 parked Closed 重开时点火该 Kind，意图 Open；订阅方须把 `Reopened` 写入 `TaskKinds`。默认邮件把重开当再次开待办发信。
- **sailflow.pure / 前加签与委派**：尽席与委派交回 CAS 重开原 `TaskId`（仅 `Closed`+`SignedForwardOut` / `DelegatedOut`）；前加签关原补 `Cancelled`，重开点火 `Reopened`（Open 意图，通道按更新）。
- **sailflow.ext / data**：`ITaskStorage.ReopenParkedState` 专用 CAS，清空办结字段并刷新 `SendAt`/`ActiveAt`；其它 Closed 不可复活。

### 修复

- **sailflow.pure / 活动 Hook 意见**：活动 Created / Ready / Executing / Executed / Completed 组袋带上命令 `Tips`。Conditions 与动态变量都没有意见时，Hook 仍能回落到 `Tips`。
- **sailflow.pure / 引用子流程键**：引用子流程启动前把子袋 `ProcessId` / `Version` / `ProcessCode` 改成子定义自己的键；嵌套子流程不改写。Start Gate、Ready / Executing 与子流程 `OnProcessStarted` 带上子件键。
- **sailflow.pure / 活动生命周期键**：Ready / Executing / Executed / Completed Hook 按当前 PI 和活动实例填写 `ProcessId` / `Version` / 业务键，不再吃办理命令袋里的父流程键；`ProcessCode` 也不再沿用命令袋，改按当前流程键解析。不改写办理中的 live context。
- **sailflow.pure / 改派对方**：ChangeAssignee 的 Created 对方只取本次换下且不在新全集里的人；同一岗历史上改派过也不再因人数不唯一留空。不唯一仍留空。
- **sailflow.pure / 活动 Created**：Created Hook 按当前活动实例及其 PI 填写 `ProcessId` / `Version` / 业务键，覆盖子流程命令袋里的父流程键；不改写办理中的 live context。
- **sailflow.pure / 活动 Completed**：只在待办属于本活动时补 `TaskId` / `SignId`。End、网关、会签容器不再带上上一岗待办。
- **sailflow.ext / data**：`ReopenParkedState` 重开 CAS 同时清空 `DueAt`，超时从再次可办时刻重算。
- **sailflow.ext / data**：`ReopenParkedState` 同时清空 `ReadAt`，`IsRead` 仍置 0；`GotAt` 保留。加签尽席与委派交回后，界面不再因旧已阅时刻显示已读。
- **sailflow.biz / 审批回写**：子流程实例的终态事件不回写 `OnFinish` / `OnAborted` / `OnReversed`。引擎仍对子实例发 `OnProcessCompleted`；业务单据终态只认主实例。
- **sailflow.pure / Notifier 对方**：Transfer / Delegate 的 Entrusted 取命令袋唯一目标人；ChangeAssignee 的 Cancelled 取本次唯一新进人、Created 取本次唯一被换下的人。目标不唯一则留空。操作人仍写在 `OperatorId`。
- **sailflow.pure / 办理人与生命周期族**：Assignee / Lifecycle Lane 接住子流程 `WfGateRejectException`，回到校验拒绝通道并保留 `ValidationCode`。
- **sailflow.pure / 子流程 Start Gate**：Gate Reject 回到父命令校验拒绝通道，带 `ValidationCode`，不再抛引擎运行时异常。
- **sailflow.pure / Notifier 对方**：`CounterpartId` 按动词显式填写；填不上留空，不再扫下一岗里第一个别人。
- **sailflow.pure / 撤回与退回**：Withdraw 离开席待办写 `Withdrawed`、活动写 `Withdrawed`、`EndType=Withdrawn`；SendBack 仍写 `SendBacked` / `Sendbacked`。串行会签子席回滚同样按命令落对应态，不再停在 Closed / Cancelled。撤回人自己已办待办保持 Completed。
- **sailflow.pure / Close 与办结**：Close 关掉当前活动全部打开待办并记 Cancelled；实例 Complete 后级联其余打开工作。Jump 当前待办仍记 Completed。
- **sailflow.pure / 创建与子流程**：CreateHook 改到 Insert 之后并带 ProcessInstanceId；Whitelist 空名单不命中。全局创建 Hook 须显式 `Match=All`。子流程启动走 Start Gate 并补子流程 `OnProcessStarted`。
- **sailflow.pure / Withdraw 与活动码**：Withdraw 的 Gate / Hook 对准被撤回已办。能定位时补 ActivityCode；级联 Cancelled 带活动。
- **sailflow.pure / Revise 与取人**：去掉 Revise 成功短路。未注册业务取人回调改为抛错。
- **sailflow.ext / 立刻归档** 与 **sailflow.biz / 办结通知**：只认 `OnProcessCompleted`，避免 Close 到 End 双发。
- **sailflow.biz / query**：个人待办/已办分页仍强制 `UserId`。管理端全量待办改走 `QueryReadyTasksMonitorPaged`，不再借用空 `UserId` 的个人 Inbox 查询。
- **sailflow.pure / Leave**：会签、协办按 `completeRate` 判定离开时，同意权与分母已是 `decimal`，阈值仍按 `float` 比较。`0.6` 的二进制误差会让「同意权刚好达到 60%」仍停在 Waiting，节点不能离开。现改为阈值收成 `decimal` 后再比较，刚好达阈即通过。
- **sailflow.pure / 办理角色**：续转建待办原先读不到目标节点的 `sf:assist` / `sf:inform`，设计期预配的协办、知会不会出待办。现按目标活动解析主办与可选协办/知会，发起或上一岗送出后各角色席一并落下。
- **sailflow.pure / Reverse**：返签原先只接受 Completed。强制结束、取消、作废后的实例现也可返签，重开最后一个已办完的人工岗并回到 Running；取消/作废时清掉的无效标记一并恢复。运行中实例仍拒绝。返签同时清空 `EndedDateTime` / `EndedUserId` / `EndedUserName`。
- **sailflow.pure / 实例存储**：`IProcessInstanceStorage.UpdateState` 增加可选 `clearEnded`（默认 false）。为 true 时默认存储把结束三列置空。自定义存储实现须跟上该契约。

### 文档

- **packfile/readme**：包说明增加引擎更新日志入口；此后纳入三包的修改以 [`doc/CHANGELOG.md`](./CHANGELOG.md) 为准。

## [1.0.5] - 2026-12-19

正式 NuGet 版本基线。此后纳入打包范围的修改从本节之上的 `[Unreleased]` 起记。
