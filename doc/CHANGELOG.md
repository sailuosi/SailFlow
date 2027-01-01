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

条目按子项目分组：`sailflow.pure` / `sailflow.ext` / `sailflow.biz`。组内写法：`- **区域**：做了什么；对宿主或运转结果的影响。`

## [Unreleased]

### sailflow.pure

- **NextStep Match=All 仍认 ProcessIds**：`Match=All` 放过流程白名单后，非空 `ProcessIds` 仍须命中。审批门面 `IfCondition<T>(order)` 继承 Handler.`ProcessIds` 时，条件袋不再落到其它流程。
- **NextStep IfCondition 糖**：`NextStepRouteBuilder` 增加 `IfCondition<TPrepare>(int order)`；`SetScopeDefaults` 可在未写名单时填入 BizChannel / GroupCodes / AppTypes / ProcessIds。宿主与审批门面可用更短的登记写法。
- **办结事件顺序**：`ProcessInstanceManager.Complete` 只改实例状态。Lane 先发该动词成功 Hook，再发 `OnProcessCompleted`。子流程续推、子流程启动、裂变补办结同样在对应动词成功之后补发。同一命令内同一实例只发一次。公开无 kit `Complete` 仍在状态改完后立即发。
- **表达式能力体**：engine 增加 `IExpressionEngine`（`EvaluateBoolean` / `Evaluate` / `Evaluate<T>` / `Interpolate`）与 `SailClient.Expressions` 单插槽；`UseExpressionEngine` 后写覆盖。未挂载时求值快速失败。`LinqDynamicConditionEvaluator` 只做连线适配，转调该插槽。`ExpressionParser` 标为 Obsolete，不再求值。表达式取人上下文补 `Sail`，走 `Interpolate`。
- **条件求值**：变量与带引号字面量比较，或作字符串成员调用时，数字形值也按字符串代入。`level=="3"` 在 `level` 为 `"1"` 时可判为否，不再因 `Int32` 与 `String` 的 `==` 抛 `ConditionEvalFailed`。无引号的数值比较（如 `level==3`、`days>1`）仍按数字代入。
- **NextStep Match**：`NextStepRouteOptions` 增 `BizChannels` / `BizTypes`（FormCode≡BizChannel；空=不限，与流程维 AND）。上下文补 `BizChannel`/`BizType`；链式糖 `ForBizChannel` / `ForBizType`。仅挂 Biz*、无流程维时流程维放行。预览未带通道则不命中 BizChannels。
- **Gate/Hook/Notifier**：注册拷贝并匹配 `BizChannels`/`BizTypes`（对齐 CreateHook）；`NotifyBatchOptions` 同步；上下文补 `BizType`。此前 Options 有字段无匹配的半残行为已消除。
- **定义级 GroupCode / AppType Match**：Options 增 `GroupCodes`（BPMN `sf:groupCode`）与 `AppTypes`（`ProcessEntity.AppType`）；空=不限，与流程维 AND，**不落实例表**。Match 前经 `SailClient.Cache`（`wf:defFacet:{id}:{ver}`）Ensure；`ProcessModelFactory.Invalidate` 同步清 facet 与 `wf:processCode`。仅挂 Biz*/Group/App、无 ProcessCodes/Ids 时 Gate/Hook/Notifier/CreateHook/NextStep 流程维均放行。链式糖 `ForGroupCode` / `ForAppType`。
- **流程根裂变属性**：`Process` 解析 `sf:fissionEnabled` 等定义级裂变字段（含上限/汇聚/熔合/`unnamedDefault`）；节点未标 `unnamedDefault` 时回退流程根。宿主可优先于 ExtraJson 覆盖运行时裂变策略。

### sailflow.ext

- **默认表达式引擎**：`sailflow.bizRule` 提供 `LinqExpressionEngine`，用 Dynamic LINQ externals 绑定条件袋，变量值不再拼进表达式源码。`UseBizExpressions` / `UseBizRuleEngines` 挂默认实例，Build 后灌进 `bindingsJson` 的 `when`。类型错误不再被吞成 false。

### sailflow.biz

- **审批门面路由**：`ISailApprovalBusiness` 正典键改为 `BizChannel`，`FormCode` 标废弃。Handler 可声明 `GroupCodes` / `AppTypes` / `ProcessIds`；Lifecycle / Completing 先按 BizChannel 取 Handler 再按范围过滤。`UseApprovalBusiness` 对每个 Handler 调用 `OnNextStepPrepare`，把本业务条件袋收进同一门面。
- **终态映射**：实例已 `Completed` 时只认随后的 `OnProcessCompleted` 做 `OnFinish`。动词成功事件（含 `OnProcessRejected`）不再 Finish。驳回结局看命令 `Operation=Reject`。
- **默认挂载**：`UseBizRuntimeDefaults` / `CreateBuilder` 在 runtime 默认之后挂表达式引擎，开箱可求值连线条件。宿主再调 `UseExpressionEngine` 则覆盖。

## [1.0.7] - 2026-12-29

### sailflow.pure

- **版本**：`VersionPrefix` 升到 1.0.7。三聚合包按此版本打本地包。
- **裂变组合收口**：会签/票签未离开时拒绝混合明细拆群；AndSplitMI 只按人复制实例并共用原群，不再走职能 StartBranch。冻结群克隆不再重建打开待办。Jump 先过裂变 Gate，拒绝明细结论，跳转后重绑活群并在到 End 时写 Partial。
- **mooSQL.Ext**：打包依赖升到 8.2.1.18。
- **信号 Start 消费账本**：`ConsumeSignal` 按投递身份 + 作业占用 `sf_signal_consume`，重投不再二次 `StartProcess`。作业保持 `Subscribed`。存量库可执行 `doc/sail/sql/2026-12-29-sf_signal_consume.sql`，或走 `doc/sail/sql/2026-12-29-1.0.6-to-1.0.7.sql`。
- **收回沟通**：`RecallConsult` 要求源座仍为 Waiting / Reading，与发起沟通一致。源座已办结则拒绝。
- **提交后批档入池**：`AcceptToPool` 失败只打日志，办理仍返回 Success。入池与 `OnTransactionCommitted` 分开收口，入池失败不再跳过生命周期钩子。
- **Outbox 序列化**：JSON 挂到 `SailDialect.Json`，宿主可换 `IJsonSerializer`。Async Hook 入队写 sanitizer 快照，Kit 与事务失败字段不进载荷；回放后再清这些字段。`SignId` / `Operation` 仍按入队事件原样回放。
- **裂变模式 P1**：发起快照 `PartialRelease` / `Threshold` 与迟到再入、达阈剩余、回归熔合策略。先放行或达阈后已通过明细进入下游；退回群返送时下一岗主群仍在则熔入，已离则再入成波。混合拆群先落退回/驳回再通过，避免通过子群先到 End 把整包办结。到 End 只收本波群，仍有存活群则推迟实例办结。拆群成功点火 `OnFissionSplit`；`QueryPack` 给出存活/放行/回改/驳回与活群、世代上限。
- **裂变模式 P0**：发起可带 `FissionItems` 绑定根群与明细；办理 `ItemDecisions` 混合结论时同事务拆群。缺省 WaitAll，通过群停在汇聚，存活明细到齐才建下一岗。退回群返送后若原岗主群仍在则自动熔合。驳回重算存活分母；部分驳回后其余到 End 写 `FinishOutcome=Partial`。未点名明细 Hold。已通过冻结行再审时不参与拆群。通过办理里夹带行级退回时，退回落点走默认上一岗，不把前进下一岗当成退回目标。未启用实例路径与原先一致；未启用却提交混合结论 Gate 失败。
- **轨迹缺口**：撤回作废覆盖普通岗与会签 MIP / MIS 路径，命中落点席发出的 Forward / Loop、带 GroupKey 的 Transition / Opinion、无边 Run，不作废改席 / 加签 / 生命周期 / 抄送 / 修订。`Revise` 成功且未写出连线时补无边 `Transition`。网关 / 自动节点中继跳同时清掉 `TaskId`，办理人保留。串行会签席间撤回按 CompleteOrder 找下一打开席；同一主令牌下多条已办结同序子实例取最近一条，避免退回后再办后撤不回。
- **轨迹时光机**：图读取统一 `IsGraphTrack`（Kind 空或 `Transition` 且 `TransitionType` 有值）。Assignee / Lifecycle 成功后写无边行；加签与未离岗 Run 在未写出新边时写无边 `Transition`。`VerbId` 空则取宿主 `sail.verbId`，再空则落 `CommandOperation`。串行会签内部退回补连线，会签撤回写 `Withdrawed`。返签写 `Reversed`；跳到历史已办岗或开始事件写 `BackwardFlying`。网关 / 自动节点连线不再复制本次办理的 Msg / Attitude / GroupKey / VerbId。`sf_track` 增加 `ti_targets` 接收人快照；存量库可执行 `doc/sail/sql/2026-12-27-sf_track-ti_targets.sql`，或走 `doc/sail/sql/2026-12-29-1.0.6-to-1.0.7.sql`。
- **方言时钟**：`SailDialect` 增加 `Clock` 插槽，默认 `DateTime.UtcNow`；宿主可挂 `LocalSailClock` 或自定义 `ISailClock`。运转写入、定时到期、Outbox 与任务办结时间改走该时钟，场景与默认宿主仍按 UTC。
- **时钟实现**：`UtcSailClock` / `LocalSailClock` 与 `UseLocalClock` 放到 `sailflow.runtime`。引擎骨架仍保证缺省 UTC；`UseSailRuntimeDefaults` 未另挂时钟时使用 runtime 的 UTC 实现。
- **AutoApprove 代办前进**：消费 `AssigneeAutoApprove` 锚点时 `RunProcess` 带上 `ProcessInstanceId`，并写入设计期下一跳活动键（空名单交给 Resolve）。系统代办才能按引擎 `ContainsKey` 过滤走出本岗，不再因缺实例键或下一跳键停在 ContinueForward。
- **任务席位**：`sf_task` 增加 `tk_aprv_state`。办结前把本席 Agreed / Refused / Abstain 写到当前待办；活动 `ai_aprv_state` 仍作节点摘要。Leave 按任务计票，后办人席位与先办人分立。旧数据缺列时，单席可回落活动态。存量库执行 `doc/sail/sql/2026-12-29-1.0.6-to-1.0.7.sql`。
- **Leave 否决嵌套驳回**：会签 `NotPassed` 同事务走 `RejectLane` 时，允许当前投票待办已办结且活动仍打开。显式驳回仍要求打开待办。
- **驳回离开收口**：驳回回跳后离开活动记 `Completed`，同活动其余打开主办待办关闭。Specified / Starter 再驳回到该岗能找到办结实例。
- **Previous 驳回落点**：沿轨迹跳过网关与非工作项，落到上一办理节点。首岗只剩开始事件时失败。
- **取消兄弟支**：`cancelBrothers` 取消相邻并行兄弟活动后关闭打开主办待办，并按 roleLeave 处理协办/知会。驳回取消范围与退回相同，只动落点相邻兄弟。
- **指定退回历史岗**：SendBack 目标若是本实例已办结工作项且不是开始事件，允许越过紧邻上一岗。默认不传目标仍落 Prev。撤回仍只撤到紧邻待办岗。
- **退回撤回轨迹**：普通任务退回轨迹写 `Sendback`，撤回写 `Withdrawed`。驳回仍写 `Backward`。

### sailflow.ext

- **裂变落库**：默认 Storage 读写 `sf_fission_item` / `sf_fission_cohort` / `sf_fission_decision`；明细 Insert/List 预留 `physicalTable`，P0 仍走默认表。`sf_act_instance` 增加可空 `ai_fission_cohort_id`。存量库可 `/dev/dbinit.html` 增量补表补列，或执行 `doc/sail/sql/2026-12-29-1.0.6-to-1.0.7.sql`。
- **撤回作废**：`InvalidateOpinionTracksByFromActivityInstance` 按被收回办理命中发送连线、墙上行与无边 Run，不再只改带 GroupKey 的行。
- **会签上一席**：`GetCompletedMiChildByMainAndOrder` 在同序多条已办结子实例时取最近一条。
- **网关轨迹计数**：`CountFromSplit` 与 `ListValidActivitiesAfterGateway` 只统计连线语义行，无边办理痕迹不再算作网关出边。

### sailflow.biz

- **裂变命令袋**：HTTP `SailFlowCommandRequest` 与 FormBiz `ToRunner` 投影明细袋之外，还投影发起策略 `FissionJoinPolicy` / `FissionThreshold` / `FissionLateItemArrival` / `FissionThresholdRemainder` / `FissionReturnFuse` / `FissionFuseSameActivity`。办理台进度走 `QueryPack`。
- **抄送落轨**：`SailCopytoService.CreateMany(kit)` 在同一事务写一条 `Copyto` 无边行，并快照接收人。流程图查询仍只返回连线语义行。

## [1.0.6] - 2026-12-23

### sailflow.pure

- **Pick 分席**：`NextActivityPerformers` 按 `Performer.AssigneeRole` 取人。主办只收 `null`/`0`，协办收 `1`，知会收 `2`；未知值不收录。无戳旧袋仍全部进主办。协办/知会自选不再因缺角色字典而空名单。
- **AndSplitMI**：并行多实例离开网关时只按主办名单拆实例。混合打戳袋里的协办、知会、未知值不再各建一条实例；无戳旧袋仍按全员拆。角色席仍由普通岗 `GenerateActivitySignInfo` 分席。
- **任务重开**：新增 `OnTaskReopened`。`Reopened` 不再映射 `OnTaskCreated`；只订创建事件的宿主不再收到重开。Notifier 仍用 `TaskNotifyKind.Reopened`。
- **活动 Hook**：活动 Created / Ready / Executing / Executed / Completed 的 `Operation` 填真实办理动词。能定位刚办结待办时，Completed 补 `TaskId` / `SignId`。
- **活动码**：`ActivityCode` 只从已知 `ActivityInstanceId` 或 `TaskId` 定位；定位不到留空，不再猜 Ready 岗或最近结束岗。配了 `ActivityCodes` 且码为空则不命中。
- **抄送动词**：新增 `FlowOperation.Copyto`。抄送 Hook 按该动词填写。仍不进办理条 Gate，Completing 白名单不含抄送。
- **回调契约**：Gate 挂同事务 Kit；命令路径 `SignId` 改为办理人，无单一待办留空。上下文补目标人、`SignForwardType`、`RejectMode`、意见。新增 `OnTaskCancelled` / `OnTaskEntrusted`，任务 Hook 的 Operation 跟真实动词。Notifier 补操作人、对方、来源动词。凡实例 Completed 补发 `OnProcessCompleted`；新建活动发 `OnActivityCreated`，活动办结发 `OnActivityCompleted`。
- **待办通知**：办理事务内多次 `FireTaskLifecycle` 先暂存，提交前按 `ProcessInstanceId` 收成 `TasksNotifyContext` 写入 Outbox；无 Scope 回落 Count=1。新增 `ITasksNotifier` / `AddTasksNotifier`；旧 `ITaskNotifier` 仍逐条 Drain。`ITaskNotifys` 继续在提交后摊平入池。
- **TaskNotifyKind**：新增 `Reopened`。同一 `TaskId` 从 parked Closed 重开时点火该 Kind，意图 Open；订阅方须把 `Reopened` 写入 `TaskKinds`。默认邮件把重开当再次开待办发信。
- **前加签与委派**：尽席与委派交回 CAS 重开原 `TaskId`（仅 `Closed`+`SignedForwardOut` / `DelegatedOut`）；前加签关原补 `Cancelled`，重开点火 `Reopened`（Open 意图，通道按更新）。
- **活动 Hook 意见**：活动 Created / Ready / Executing / Executed / Completed 组袋带上命令 `Tips`。Conditions 与动态变量都没有意见时，Hook 仍能回落到 `Tips`。
- **引用子流程键**：引用子流程启动前把子袋 `ProcessId` / `Version` / `ProcessCode` 改成子定义自己的键；嵌套子流程不改写。Start Gate、Ready / Executing 与子流程 `OnProcessStarted` 带上子件键。
- **活动生命周期键**：Ready / Executing / Executed / Completed Hook 按当前 PI 和活动实例填写 `ProcessId` / `Version` / 业务键，不再吃办理命令袋里的父流程键；`ProcessCode` 也不再沿用命令袋，改按当前流程键解析。不改写办理中的 live context。
- **改派对方**：ChangeAssignee 的 Created 对方只取本次换下且不在新全集里的人；同一岗历史上改派过也不再因人数不唯一留空。不唯一仍留空。
- **活动 Created**：Created Hook 按当前活动实例及其 PI 填写 `ProcessId` / `Version` / 业务键，覆盖子流程命令袋里的父流程键；不改写办理中的 live context。
- **活动 Completed**：只在待办属于本活动时补 `TaskId` / `SignId`。End、网关、会签容器不再带上上一岗待办。
- **Notifier 对方**：Transfer / Delegate 的 Entrusted 取命令袋唯一目标人；ChangeAssignee 的 Cancelled 取本次唯一新进人、Created 取本次唯一被换下的人。目标不唯一则留空。操作人仍写在 `OperatorId`。
- **办理人与生命周期族**：Assignee / Lifecycle Lane 接住子流程 `WfGateRejectException`，回到校验拒绝通道并保留 `ValidationCode`。
- **子流程 Start Gate**：Gate Reject 回到父命令校验拒绝通道，带 `ValidationCode`，不再抛引擎运行时异常。
- **Notifier 对方**：`CounterpartId` 按动词显式填写；填不上留空，不再扫下一岗里第一个别人。
- **撤回与退回**：Withdraw 离开席待办写 `Withdrawed`、活动写 `Withdrawed`、`EndType=Withdrawn`；SendBack 仍写 `SendBacked` / `Sendbacked`。串行会签子席回滚同样按命令落对应态，不再停在 Closed / Cancelled。撤回人自己已办待办保持 Completed。
- **Close 与办结**：Close 关掉当前活动全部打开待办并记 Cancelled；实例 Complete 后级联其余打开工作。Jump 当前待办仍记 Completed。
- **创建与子流程**：CreateHook 改到 Insert 之后并带 ProcessInstanceId；Whitelist 空名单不命中。全局创建 Hook 须显式 `Match=All`。子流程启动走 Start Gate 并补子流程 `OnProcessStarted`。
- **Withdraw 与活动码**：Withdraw 的 Gate / Hook 对准被撤回已办。能定位时补 ActivityCode；级联 Cancelled 带活动。
- **Revise 与取人**：去掉 Revise 成功短路。未注册业务取人回调改为抛错。
- **Leave**：会签、协办按 `completeRate` 判定离开时，同意权与分母已是 `decimal`，阈值仍按 `float` 比较。`0.6` 的二进制误差会让「同意权刚好达到 60%」仍停在 Waiting，节点不能离开。现改为阈值收成 `decimal` 后再比较，刚好达阈即通过。
- **办理角色**：续转建待办原先读不到目标节点的 `sf:assist` / `sf:inform`，设计期预配的协办、知会不会出待办。现按目标活动解析主办与可选协办/知会，发起或上一岗送出后各角色席一并落下。
- **Reverse**：返签原先只接受 Completed。强制结束、取消、作废后的实例现也可返签，重开最后一个已办完的人工岗并回到 Running；取消/作废时清掉的无效标记一并恢复。运行中实例仍拒绝。返签同时清空 `EndedDateTime` / `EndedUserId` / `EndedUserName`。
- **实例存储**：`IProcessInstanceStorage.UpdateState` 增加可选 `clearEnded`（默认 false）。为 true 时默认存储把结束三列置空。自定义存储实现须跟上该契约。

### sailflow.ext

- **data**：热分表白名单若清洗后后缀冲突，构造路由时直接失败，避免两套 ProcessId 共表。编码本身未改。
- **data**：默认仓储挂上 `ISignalConsumeStorage`。
- **msg**：RabbitMQ 发布写入 MessageId，消费时带给 `SignalEntity.DeliveryId`。
- **localize**：补收回沟通「源座须仍打开」中英文案。
- **data**：默认任务 / 流程实例 / 活动实例仓储的 `UpdatedDateTime` 跟当前方言时钟走；Build 后重挂时钟仍取新实现。
- **data**：`ITaskStorage.ReopenParkedState` 专用 CAS，清空办结字段并刷新 `SendAt`/`ActiveAt`；其它 Closed 不可复活。
- **data**：`ReopenParkedState` 重开 CAS 同时清空 `DueAt`，超时从再次可办时刻重算。
- **data**：`ReopenParkedState` 同时清空 `ReadAt`，`IsRead` 仍置 0；`GotAt` 保留。加签尽席与委派交回后，界面不再因旧已阅时刻显示已读。
- **立刻归档**：只认 `OnProcessCompleted`，避免 Close 到 End 双发。

### sailflow.biz

- **UseBizAction**：注明流程定义可含脚本与 BPMN SQL，保存授权由宿主负责。
- **抄送写入**：`SailCopytoService.CreateMany` 可走办理 kit；无 kit 时自开连接并自管事务，Insert 与点火同提交或同回滚。点火前按实例补 `BizChannel` / `Version` / `ProcessCode`。
- **审批回写**：默认终态订 `OnProcessReversed`，门面新增 `OnReversed`。Completing 默认除 Start、Urge 外全部办理动词。Close 到 End 经 Completed 走 `OnFinish`，同一实例只收口一次。
- **审批回写**：子流程实例的终态事件不回写 `OnFinish` / `OnAborted` / `OnReversed`。引擎仍对子实例发 `OnProcessCompleted`；业务单据终态只认主实例。
- **办结通知**：只认 `OnProcessCompleted`，避免 Close 到 End 双发。
- **query**：个人待办/已办分页仍强制 `UserId`。管理端全量待办改走 `QueryReadyTasksMonitorPaged`，不再借用空 `UserId` 的个人 Inbox 查询。

### 文档

- **packfile/readme**：包说明增加引擎更新日志入口；此后纳入三包的修改以 [`doc/CHANGELOG.md`](./CHANGELOG.md) 为准。

## [1.0.5] - 2026-12-19

正式 NuGet 版本基线。此后纳入打包范围的修改从本节之上的 `[Unreleased]` 起记。
