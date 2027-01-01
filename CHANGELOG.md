# sailflow 仓库更新日志

本文件记录**未纳入引擎 NuGet 打包**的主要功能点变化：场景测试、单元测试、Demo、文档、样例宿主等。

引擎包（`sailflow.pure` / `sailflow.ext` / `sailflow.biz`）的修改一律记入 [`doc/CHANGELOG.md`](./doc/CHANGELOG.md)；同一改动若既动引擎又动场景或 Demo，两边各记各的影响面。

## 记录规则

- 只记主要功能点：新场景覆盖、Demo 可感知能力、测试门禁口径、接入文档结论变化。
- 不记琐碎排版、无行为注释、与功能无关的文件搬迁细节。
- 未进正式三包的 `src/core/ext/graph` 若有功能变化，记在本文件。
- 当前未发版内容写在 `[Unreleased]`。引擎发版不强制收口本文件；需要对照时按日期或对应引擎版本补一节。

## [Unreleased]

### docs · tests · pack

- 临时本地包 `1.0.7-bizfacade.1`（`release/`）。OA / miniapi 与 zhxtapi 已改引用；门面按 `BizChannel` 路由，Handler 可声明 GroupCodes / AppTypes / ProcessIds，并由 `OnNextStepPrepare` 收口条件袋。
- 新增 [专题-biz参数](./doc/sail/biz/专题-biz参数.md)：§0 按组列出每个参数的功能界面、用途设定、存储与引擎态度；后文补实例 `biz*`、流程分类 `AppType`、定义分组 `GroupCode`、节点业务属性的匹配与宿主界面差异。
- 审批门面能力钉死：bizhooks 改走官方 `useApprovalBusiness`；新增 H32 Completing 拒绝、H33 门面 Prepare 注入 days、H34 未登记通道不回写、H35/H36 GroupCodes 未命中/命中。单测补 TryGet/GetRequired、Completing 拒绝与范围、Lifecycle 终态与分组、Prepare 范围继承。场景 Host 可读 `seed.bizChannel`。
- 审批门面：Registry / Completing / OnNextStepPrepare 单测改为 BizChannel；覆盖 GroupCodes 未命中放行、业务 Prepare 按通道写袋、`IfCondition<T>(order)`。OA 请假 Prepare 改由 Leave Handler 的 `OnNextStepPrepare` 登记。业务回写专题与 sailflow-biz-form 说明同步。
- 办结钩子顺序：H01 钉最后一岗 `OnProcessContinued` 先于 Completed / OnFinish；H11 / H12 改为先 Closed / Jumped 再 OnFinish。生命周期、钩子契约与办理动词说明改为动词成功后再发 `OnProcessCompleted`。
- 引擎单测改走 `LinqExpressionEngine` / `IExpressionEngine`：引号注入、`level=="3"`、无引号数值、标识符边界、`Interpolate`；覆盖后注册覆盖、连线求值走覆盖实现、未挂引擎抛错、`bindingsJson` 灌引擎。
- NextStep / 分支条件 / 分层文档：默认 LINQ 实现下沉 ext；连线、规则 `when`、表达式取人共用 `SailClient.Expressions`。
- 临时本地包 `1.0.7-complete-after-verb.1`（`release/`）；zhxtapi 已改引用。
- 引擎单测：`level=="3"` 在数字形 `level` 上按字符串比较；无引号 `level==3` / `days>1` 仍按数值。
- 临时本地包 `1.0.7-levelstr.1`（`release/`）；zhxtapi 已改引用。
- NextStep / 业务回写文档：`BizChannels`/`BizTypes` 覆盖 Prepare 与 Gate/Hook/Notifier（不再写「仅 CreateHook」）。
- `NextStepRouteMatchTests`：覆盖 BizChannels AND、仅 Biz* 白名单、与 BizTypes 组合。
- 场景 `--all-suites` 通过后打临时本地包 `1.0.7-bizch.1`（`release/`）；zhxtapi 已改引用。
- 定义级 `GroupCodes`/`AppTypes` Match：特性说明 + 引擎单测（仅挂族码/分类可命中；空定义面不命中）。
- 临时本地包 `1.0.7-group.1`（`release/`）；zhxtapi 已改引用。
- 流程级裂变改由 BPMN 根属性（`sf:fission*`）配置；设计器「流程设置 → 裂变明细」读写 XML，ExtraJson 仅作无声明时回退。
- 临时本地包 `1.0.7-fissionxml.1`（`release/`）；zhxtapi 已改引用。

### samples/demos/miniapi · oa

- miniapi 与 OA 开发/发布宿主改接本地包 `sailflow.biz` `1.0.7-bizfacade.1`。OA 后端从仓库根 `release/` 还原；开发期 mooSQL / Hangfire 仍用仓外源码。
- 列表复制保存带上源流程 Id/版本；新建定义克隆源 BPMN，并把 process@id、名称、编码、版本和 BPMNPlane 改写到新流程。模板「复制到单位」同样改写 XML 流程根身份。

## [1.0.7] - 2026-12-29

### samples/demos/hooks · miniapi

- miniapi 与 OA 打包宿主的 `mooSQL.Ext` 升到 8.2.1.18。
- Schema 建 `sf_signal_consume`。hooks 样例同时建投递+作业唯一索引。

### samples/demos/oa

- Schema 建 `sf_signal_consume` 及投递+作业唯一索引。存量库也可执行 `doc/sail/sql/2026-12-29-sf_signal_consume.sql`，或走 `doc/sail/sql/2026-12-29-1.0.6-to-1.0.7.sql`。
- 更多设置可选裂变汇聚策略、达阈门槛与剩余、迟到再入。办理台进度行展示存活 / 待汇聚 / 回改 / 已放行 / 驳回 / 活群 / 世代与当前策略。
- 更多设置可开关裂变与「发起必须带明细」。发起页纳入明细列表；办理壳展示本群明细、冻结行只读、其它活群摘要。行级结论随既有通过 / 退回 / 驳回 / 返送提交，不新造动词。FormBiz 发起可携带 `FissionItems`。存量库需 `/dev/dbinit.html` 对 sail 域增量补表，或执行 `doc/sail/sql/2026-12-29-1.0.6-to-1.0.7.sql`。
- 办理页「流程记录」对 `RecordStatusInvalid=1` 标已撤回，时光机仍列出该行。
- 办理页「流程记录」改读工作台下发的 Track 全表，按 Kind / VerbId 回放转办、加签、中间票、终止与抄送；批示墙仍按 GroupKey，流程图仍只高亮连线。抄送接口与痕迹同一事务提交。超时 / 策略代办写 `sail.trackSource` 前 ElevateAdminOps。

### tests/scenario

- 新增 **S233** 票签未离开拒绝混合拆群、**S234** 熔合后冻结群不重建待办、**S235** AndSplitMI 共用一群、**S236** Jump 拒绝明细结论、**S237** 部分驳回后跳到结束写 Partial。场景 Host 的 jump 可读明细袋。
- 场景建表补 `sf_signal_consume`。`ConsumeSignal` 信号 Start 走消费账本。
- 新增 **S142** PartialRelease 下一岗主群仍在则熔入、**S143** 主群已离则再入成波、**S144** Threshold 半数到达即放行。场景 Host 发起可读汇聚策略，办理后打印进度行。
- 新增 **S138** WaitAll 退回再熔合、**S139** 退回后再拆、**S140** 未点名 Hold、**S141** 未启用裂变零行为与混合结论 Gate。场景 Host 的 start / approve / sendBack / reject / resend 可读明细袋。
- 收紧 **S01** / **S08** / **S45** / **S46** / **S54** 连线动词为 exact；**S45** 断言一审发出的 Forward 已作废。补 **S50** / **S78** / **S98** 中间票、**S55** 修订、**S32** 委派回转、**S41** 挂起恢复的 commandVerbs。新增 **S137** 串行会签内部退回后再撤上一席，并断言无边 Run 已作废。
- `expect.tracks.verbs` 默认只收连线语义行，无边办理行不再打断既有 hop 断言。补 **S03** 加签、**S11** 转办、**S49** 终止、**S54** 返签 `reversed`、**S86** 驳回终止、**H30** 抄送的 commandVerbs；**S46** / **S102** 跳转仍断言连线 `forward`。

### tests/sailflow.engine.tests

- 单测覆盖热分表后缀清洗碰撞，以及白名单 `proc-1` / `proc_1` 拒绝启用。
- 单测覆盖 JSON 方言挂载与替换、Outbox 快照保留 SignId / Operation、带 Kit 入队经 UseBizJson / STJ 均可序列化，以及未 Capture 时 Newtonsoft 仍因 Kit 自引用失败。
- 单测覆盖 PartialRelease 有到达即可放行、Threshold 半数/达阈后剩余，以及冻结通过行不可再办。
- 单测覆盖裂变发起上限、BizPK 重复、驳回重算存活分母、WaitAll 到齐判定与回归熔合条件。
- 单测覆盖撤回作废命中发送轨 / 墙上行 / 无边 Run、改席与加签保留，以及中继跳清 `TaskId`、无边 Revise 不当边。
- 单测覆盖 `IsGraphTrack`、Opinion / 无边行不进图跳，以及 `ApplyTraceFromContext` 宿主 `sail.verbId` 优先于 `FlowOperation`。

### pack / 文档

- 三聚合包 VersionPrefix 升到 **1.0.7** 并打本地包。入口文档与安装示例对齐本地 `release/`；未推 nuget.org。
- 新增 [`doc/sail/sql/2026-12-29-1.0.6-to-1.0.7.sql`](./doc/sail/sql/2026-12-29-1.0.6-to-1.0.7.sql)：存量 SQL Server 可重复补 `tk_aprv_state`、`ti_targets`、`sf_signal_consume`、裂变三表及活动群令牌列。OA 仍可走 `/dev/dbinit.html`。
- 能力基线、成熟度、全功能地图、theme / skills 入口口径升到 1.0.7。裂变改为 P0–P2 已实施、待宿主联调。场景覆盖面默认套件计数对齐 engine 239。

### doc

- 裂变模式审计关闭并归档：P0-01–P1-07 已修，原 17 个反例随默认套件复测通过。第 4 节独立验证与宿主联调另开一轮。该稿已迁入 `doc/audit/done/`。
- 开放余量审计关闭 P2-R1-3 / R4-22 / 27 / 35 / 36：Outbox 至少一次靠消费端幂等；热分表碰撞拒启；脚本保存归宿主授权；信号 Start 用消费账本；收回沟通要求源座仍打开。该稿已迁入 `doc/audit/done/`。
- 钩子契约写明 Outbox 回放的 SignId / Operation 是事件快照，不是当前授权人；Kit 由入队 sanitizer 剥离。开放余量审计关闭 P1-N15、P2-R1-8。
- 拍板关闭 P1-N14：提交后批档入池失败不回压办理结果；可靠性专题、事务一致性引擎篇与回调设计同步口径。
- 裂变模式 P1 已接线：PartialRelease / Threshold、CatchUpThenReenter、OnFissionSplit 与进度查询。专题状态改为 P1 已接线；P2 设计器图元仍未做。现行以专题 **P0–P2 已实施，待宿主联调** 为准。
- 裂变模式 P0 已接线：引擎群令牌、WaitAll、回归熔合与 OA 办理台明细表落地。专题状态改为 P0 已接线；P1 / P2 仍未做。
- 修订裂变模式：子群退回再回来时，目标岗仍有同批活群则自动熔合；主群已离开该岗则不召回，子群单独成波。先放行后再入缺省为能追上则熔、追不上则新开一波。
- 修订裂变模式落库：明细表按流程定义 `ProcessId` 预留热分表，默认关、白名单与轨迹 / 变量同一套路由；群表首版仍单表。引擎尚未接线。
- 裂变模式 D1–D8 拍板：缺省 WaitAll、未点名 Hold、存活集清空走驳回终态、部分驳回后其余到 End 标 Partial 办结、回归 Auto 熔合、单批上限 200、与职能并行清兄弟分开关、先放行后再入 CatchUpThenReenter。
- 拍板并行独立 AI 的退回 / 驳回兄弟策略：默认不影响其它 AI，办理策略可改为取消兄弟；撤回仍强制清兄弟。写入 [专题-退回](./doc/sail/OA/专题-退回.md) 与裂变模式 D7；审计 P1-R4-41 据此关闭。现行引擎默认已是不清兄弟。
- 钩子两轮审计迁入 [`doc/audit/done`](./doc/audit/done/)。现行内部契约写入 [theme/专题-钩子回调契约.md](./doc/sail/theme/专题-钩子回调契约.md)：Gate Kit、SignId 办理人、任务 Kind 分事件、到 End 先 Completed、活动真实动词、活动码留空、`FlowOperation.Copyto`。产品文档与技能包改指向该专题。
- 流程 ID 对齐审计迁入 [`doc/audit/done`](./doc/audit/done/)。现行内部契约写入 [theme/专题-流程ID语义.md](./doc/sail/theme/专题-流程ID语义.md)：`ProcessDefId` 与 `ProcessId` 分层、运转只认实例主键、子流程 `subId` 钉定义行、业务挂接按 `Biz*`。发号专题改指向该契约。
- 2026-12-06 全量专题对齐快照迁入 [`doc/audit/done`](./doc/audit/done/)。P0/P1 文档订正与当日实现债仍成立；现行对齐以 1.0.6 能力成熟度、全功能地图与各专题正文为准。测试与宿主 backlog 仍开，已写在全功能地图核对纪要。
- 修订 [theme/专题-轨迹.md](./doc/sail/theme/专题-轨迹.md)：Revise 不写边；中继跳清 TaskId；撤回作废口径与 OA 已撤回标记；去掉「未改引擎 / 现行未写」过期表述。
- 新增并修订 [theme/专题-轨迹.md](./doc/sail/theme/专题-轨迹.md)：拍板时光机以 `sf_track` 为唯一权威；`TrackKind` 与 Lane 同口径（`Transition` / `Assignee` / `Lifecycle`，另 `Copyto` / `Opinion`），分类不加列。图读取只认带 `TransitionType` 的连线语义。P0–P3 已落地。
- 首页 README 收成简介、安装、架构、办理特点与动词明细；修好转贴后断裂的链接、代码块与目录树，去掉前后两段重复介绍。原「核心能力一览」十项及分节表述保留。

### tests/scenario

- 补 18 条办理特点场景：**S31** 认领后核对认领人待办与旁人 Inbox 空；新增 **S132** / **S133** 认领后拒签按驳回、撤销签收按退回；**S134** 二审退回申请人；**S135** 二审 Close 办结；**S136** 申请人催当前岗。**H30** 办结后抄送、**H31** 重复抄送。引擎 Host 的 `urge` 允许对任意打开待办催办。
- 新增 **oahost** 套件（net10）：挂委托 Filter、超时盖章、自动过 Hook；同步 `TickOnce`，不启 JobWorker 循环。动词 `seedSurrogate` / `forceDue` / `runHostJobs`。**O01–O07** 覆盖委托窗内/窗外、超时同意/拒绝/提醒、同人跳过、`approveType=2` 自动通过。CLI `--all-suites` 计入 oahost。`skipExpression` 仍落盘未消费，不立场景。
- OA Demo 的 NodePolicy 作业抽出可同步调用的 `TickOnce`；超时同意与策略代办 `RunProcess` 写入 `ProcessInstanceId` 与下一跳键，系统代办才能离开本岗。
- 引擎缺陷 **B-2026-1224-A 至 G** 关闭后，钉住场景按产品期望通过。**S08** / **S94** 轨迹断言改为 `sendback`；**S45** 补 tracks=`withdrawed`。驳回 **S07** 仍为 `backward`。
- 补分支条件与办理人钩子场景 **S116–S131**：XOR 空袋负向、`seed.variables`、Prepare 不覆盖请求袋、NextStep Filter 禁用出口、Or 双支/默认支、XOR 双真 priority、FixedUsers / ProcessRelative Starter·PrevSender / BusinessCallback / Expression / JobRelative / UnitMap、办理人 Filter 去人。既有 **S12 / S12b / S13 / S43 / S62 / S70 / S70b** 加预览排除未命中支与对侧 Inbox 空。Host 挂 `S13_PREPARE` Prepare、`S120_FILTER` Filter、`ScenarioDuty` 回调、S128 去人 Filter；未点名下一岗时仍写入下一跳键，空名单交给设计期 Resolve。查询断言补 `excludesNextActivityIds` / `nextDisabledActivityIds` / `nextUserIds`。
- 补 OA 可配置行为场景 **S112–S115**：GroupRace 认领只旁关同组、沟通未阅办时驳回/退回失败、Captain 认领负向、并行驳回 `cancelBrothers`。
- 补 OA 可配置行为场景 **S94–S111** 与 **H29**：退回 Prev / 指定历史岗、`cancelBrothers`、沟通锁、`vetoPolicy` Any/Threshold/Soft、`completeCount`、Vote None、Jump Startup、Leave 否决 NodePolicy 四态、Collaborate 认领负向、Resend 重建会签席。Host 接线 `sendBack.toActivity`、`cancelBrothers`、`resend.recreateMultipleInstance`、`approve.opinionAttitude`。
- 补驳回 / 撤回场景：Host `reject` 可写 `rejectMode` / `rejectReturnActivityId`。**S07** 断言离开席 Completed、轨迹 `backward`。新增 **S84–S89**（Starter / Specified / Terminate / 首岗无上一节点 / Specified 缺目标 / 非法模式）与 **S93**（驳回后 Resend 失败再 Approve）。**S45** 断言撤回人已办保持 Completed。新增 **S90–S92**（下一手已办撤回失败、办结后撤回失败、撤回后再办结）。**H02** / **H21** 加强离开席与业务门面计数；新增 **H28** 驳回 Terminate 走 `OnProcessTerminated` / `BizAborted`。
- 新增 **S83 主办协办知会自选**：发起时主办、协办、知会都走 Pick，`toActors` 按角色打戳后三席同时待办；协办、知会通过被拒；主办办完后协办待办按默认 Cancel 关闭，知会待办按默认 Keep 仍在。回归 **S82**（主办 Pick + 协办 Fixed）与无戳旧发起。
- 场景 Host 的 `toActors` 项可写成 `{ actor, assigneeRole }`，写入 `Performer.AssigneeRole`。
- 场景 Host 的 `queryTaskView` 在活动已离开、知会 Keep 待办仍打开时，回落到打开待办扫描，避免 `GetTaskOfMine` 只认活动 Ready 而漏席。扫不到打开待办时抛回 `GetTaskOfMine` 原异常，不再盖住其它查询错误。

### tests/sailflow.engine.tests

- 方言时钟单测：默认仍是 UTC；挂 runtime 的 `LocalSailClock` 后新任务 `ActiveAt` 的小时与本地一致；重挂时钟后仓储包装跟新实现。
- Leave 单测覆盖同活动先 Refused 再 Agreed、先 Agreed 再 Refused；`LeaveSeatProjector` 优先读任务席位。
- 补 Pick 按 `AssigneeRole` 分席、无戳旧袋全进主办、未知值不收录；以及 AndSplitMI 主办过滤：混合打戳袋只留主办，无戳旧袋原样保留。

### doc

- [`doc/sail/bugs`](./doc/sail/bugs/README.md) 将 B-2026-1224-A 至 G 标为已关闭，并回写场景覆盖面。缺陷篇正文仍先写触发条件，再写现象、影响，其后才是运行证据与代码落点。
- [特性说明-生命周期](./doc/sail/特性说明-生命周期.md)：驳回回跳离开活动记 `Completed`。
- [专题-办理角色](./doc/sail/theme/专题-办理角色.md) §5.4 收口为方案 B：同一 `NextActivityPerformers` 袋按项上 `AssigneeRole` 分席。无戳旧袋仍全部进主办；协办/知会 Pick 无对应戳则该席空名单。
- [目录-能力成熟度](./doc/sail/目录-能力成熟度.md) 升到 **1.0.6** 速览：减签按码表默认开；补协办/知会、抄送、票签、办理角色与 Join·迟到令牌；两段式承办仍不跟；回调与存储契约跟 1.0.6。`doc/sail` 根索引补齐对应 theme 条目。
- 办理动词成熟度按 1.0.6 收口为**稳定**： [目录-能力成熟度](./doc/sail/目录-能力成熟度.md) 与 [特性说明-引擎能力基线](./doc/sail/特性说明-引擎能力基线.md) §3 对齐。码表默认关、Cancel 族暂缓只写 Host。本版逻辑变动记加签尽席重开原号；钩子契约变更单列。
- 现行入口口径对齐 **1.0.6**：`doc/README`、`doc/sail` / theme / skills 索引、能力基线文首、全功能地图、bootstrap 包版本。要素表补票签与反转口径；Pick 分席、`clearEnded`、前加签/委派重开原号、`ITasksNotifier` 写入对应专题与接入技能。历史 1.0.0 审计 / 博文 / 落地记录保持当时口径。

### samples/demos/oa

- 权限配置页按设计稿落地：职责授予台左侧选职责，右侧同时展开访客、资源和词条；访客/资源集合与词条定义可在页内维护。空库时先给出三步起步引导。接口字段按 PascalCase 归一后展示真实名称和成员。夜色规则只挂在 `html.dark`，日间浅色授予台不变。原 HTML 设计稿仍保留作对照。
- 夜色主题下，流程办理与管理页补齐卡片、筛选条、英雄区搜索、流程图、流程记录意见、批量办理、门户推送列表、流程编辑、设计器和表单设计器的深色表面与文字对比。规则只挂在 `html.dark`，日间白底卡片和浅色工作台外观不变。
- 夜色里仍走 Element 默认 `#141414` 的流程卡片和左栏改为抬升后的深灰蓝表面，发起大厅、常用语、请假、委托和办理列表不再整块发黑。日间白底不受影响。
- 设置下的门户、系统管理、访问控制、平台扩展和基础设施页，夜色不再套白底页面壳；卡片、表格和对话框改用抬升后的深色表面，表头文字可读。日间白底页面壳不变。
- 应用皮肤后，真实页面大背景补上预览稿同款纹样：整页铺氛围底，玻璃侧栏与 formcard 再叠一层纹样，避免毛玻璃模糊后看不见装饰。
- 我的待办开通批处理：勾选后按同一流程同一节点分组进入批量面板；跨组时先选分组，也可走跨流程转办。批量工具栏只显示共同可用的流程动词，并按节点按钮配置的排序、重要性、主题和「更多」二级排布。点动词打开批量弹窗，选人、常用语、后继槽位与单笔办理同一套组件；选项相同的实例自动合并，组内共同候选人一次选定。确定后回填面板。开关决定是否纳入提交，勾选只圈定弹窗范围。右侧可切换查看当前实例的审批详情、流程图、流程记录、关联流程和流程说明。底部按条提交，结果分别回写到卡片。单笔办理页交互不变。
- 批量办理页去掉常驻说明文字：开关、勾选、右侧查看、共同按钮和提交口径收进问号图标，点开后以浮动小窗查看。
- 新增待办批处理 HTML 设计稿：勾选后批量工具栏只显示共同可用的流程按钮；点按钮打开批量版二级弹窗。后继活动、态度、退回节点或转办范围相同的实例自动合并折叠，可批量设置，组内共同候选人可一次选办理人；点展开后实例折叠面板紧挨组标题下方、批示控件之上，可将某条拆出折叠组。一级面板用开关决定是否纳入提交，关闭后卡片置灰；勾选框只决定二级弹窗范围。二级弹窗确认按钮简化为「确定」。右侧可切换查看当前实例的审批详情、流程图、流程记录、关联流程和流程说明。定稿前不改办理页。
- OA 宿主挂 `UseLocalClock()`，运转写入、超时扫描、委托窗与办理台比较改走 `DateTime.Now`。待办卡片时间与停留时长按本地墙钟解析；接口若带 `Z` 或偏移则先换成绝对时刻。最近办理时间取实例更新、当前待办激活/发送与最近轨迹中的最晚值。存量 UTC 运转时间需按 [`samples/demos/oa/doc/clock-local.md`](./samples/demos/oa/doc/clock-local.md) 手工加 8 小时，不在启动或请求路径自动改库。
- OA 增加五套氛围皮肤（海军雾、晨雾蓝、暖沙金、青瓷、暮紫）：左栏底部工具栏在消息图标后放衣服皮肤按钮，打开配色稿预览，点应用后整站换氛围底、背景纹样和主色；各页 formcard 标题改为方案 A 通栏，带洗色与底纹。选择写入本地，刷新后仍在。
- 新增页面主标题栏 HTML 对照稿：现行 formcard 与通栏分割、模块徽章、路径眉题、状态同行、工具分层五套方案，可切换流程模板中心、流程设计、我的待办、回调死信和浅色/深色，便于选定后再改各页标题。
- 主标题栏选定方案 A 后补配色妆点稿：按现页微透玻璃卡，给出海军雾、晨雾蓝、暖沙金、青瓷、暮紫五套；整页铺氛围色和背景纹样，标题栏带洗色与底纹，可切换样页与深色。
- 流程模板中心按细化稿落地：左栏来源与目录筛选，中栏按分类列出或切图种画廊，右侧创建单位草稿或用此模板创建。目录行只负责挑选，停用模板不能创建草稿；单位管理员只读源流程，只能查看设计。创建单位草稿改为右侧抽屉。
- 新增流程模板中心 HTML 设计稿：左栏按来源、分类、归属、状态筛选，中栏目录按分类列出，右栏创建单位草稿；标准图种与业务样例改成可点选画廊，便于对照现网页改版。
- 流程模板中心设计稿补细化：主色沿用 `#16325c`，目录图标按 OA / CRM / ERP / 联调种子分色，选中行左侧色条；列表只负责挑选，创建单位草稿做右侧唯一主按钮。并给出浅色、深色和单位管理员只读预览。
- 流程管理菜单、页面标题与模板中心跳转由「单位流程配置」统一改为「流程设计」，侧栏、页签和页面标题同步显示新名称。
- 新增单位流程配置 HTML 设计稿：三套对照方案（紧凑台账、主从配置、分类目录），名称回到主列，次要操作收进更多或右侧配置栏，便于对照现网页改版。
- 单位流程配置选定方案 B 后补细化稿：左栏组织/分类/状态，中栏分组列表，右栏配置与运行按钮分层；主色沿用 `#16325c`，并给出浅色、深色和公共只读预览。删除改为仅右侧栏归属标签后的小图标，列表不放删除，只读流程不显示。
- 单位流程配置按方案 B 落地：左栏组织树默认展开，并带分类、状态条数；中栏按分类列出流程，可搜索名称或编码；右侧配置打开设计、编辑、审批人、启停、调试、升级和复制。删除只放在右侧归属标签后，确认后才执行。组织上下文为空时回落 SysOrg 树。公共/模板对单位管理员只读，可查看设计或创建单位草稿。
- 任务管理、流程实例管理改为待办同款左右栏卡片：左栏分类+流程树带条数，右栏卡片展示标题、停留时长和淡色标签/#666 内容；卡片不可点，右侧一个大主按钮，其余操作为下方文字按钮。任务管理主按钮为查看；实例管理主按钮为详情，运维、强制结束、门户补推为文字按钮。列表/卡片只切右侧 `vclist`，由翻页栏切换，左树和右栏工具条保持不变。
- 流程表单改为待办同款卡片：左栏组织与归属筛选带条数，右栏卡片显示名称、编码、创建人、版本和归属；主按钮编辑，删除为文字按钮。列表/卡片只切右侧 `vclist`，由翻页栏切换，左栏筛选保持不变。组织上下文为空时回落 SysOrg 树。
- 回调死信改为待办同款左右栏：左栏状态、类型、流程编码带条数，右栏卡片显示处理器、事件、流程编码、重试次数和最近错误；死信主按钮为重试，批处理可重试选中项。列表/卡片只切右侧 `vclist`，由翻页栏切换。
- 发起绑定改为待办同款左右栏：左栏启用状态、业务键、组织带条数，右栏卡片显示业务键、流程键、组织和启用状态；主按钮编辑，删除为文字按钮。列表/卡片只切右侧 `vclist`，由翻页栏切换。新建仍走原对话框。
- 办理台分类树与列表支持管理端全量：`todo/tree`、`process/tree` 在 `mine=false` 时按平台管理员鉴权；全量待办/实例列表可按分类、流程和关键字筛选。
- 新增发起大厅 HTML 设计稿：快捷办理、最近发起、组织与分类筛选、常用收藏和发起预选抽屉，便于对照现网页改版。
- 新增流程委托 HTML 设计稿：规则卡片、状态与流程筛选、当前覆盖、我的代理/被代理待办，以及右侧新增编辑抽屉，便于对照现网页改版。
- 发起大厅按设计稿改版：左栏组织+分类（带条数），右栏快捷办理、最近发起和分类目录；卡片显示编码、分类与公共/单位范围，星标设常用。分类按流程 `AppType` 对照分类目录，未绑定的进未分类。点卡片仍进入发起页并带上流程预选。
- 流程委托按设计稿改版：左栏规则状态与流程范围，右栏当前覆盖和规则卡片；卡片显示代理人、默认/部门规则、时间窗和启停。我的代理、被代理的改为待办卡片，查看仍进流程详情。新增编辑改为右侧抽屉，组织树在单位上下文为空时回落 SysOrg。
- 我的常用语改为左栏启用筛选、右栏卡片列表；卡片显示顺序、内容和启停，编辑改右侧抽屉，上移下移仍按全量排序。请假申请改为左栏状态与类型筛选、右栏卡片；卡片显示事由、类型、天数、起止和流程进度，详情为主按钮，提交与流程为下方文字按钮。新建请假改成类型选择、起止和事由表单，保存草稿与提交审批逻辑不变。
- 我的待办改为左栏流程分类+流程两级树（带条数）、右栏卡片列表；卡片显示缓急、实例标题、类型/发起单位/发起人、当前节点与发起/最近办理时间。停留时长跟在标题后，按分/小时/天/月/年显示。卡片本身不可点，右侧仅保留大主按钮办理，详情放在主按钮下方文字按钮。卡片字段标签用淡色，内容用 #666，标题与标签层次分开。全选可用，批处理仅占位。
- 我的已办、我的流程、抄送我的按待办同一套左右栏卡片改版：左栏分类+流程树带条数，右栏卡片展示标题、停留时长和淡色标签/#666 内容；卡片不可点，右侧一个大主按钮，其余操作为下方文字按钮。已办保留全部/已完成/处理中/已逾期筛选，我的流程保留状态筛选与撤销，抄送未阅可点已阅。全选可用，批处理仅占位。
- 侧栏卡片菜单恢复下级缩进：每一级子菜单相对上一级多出约 1 个字宽，展开后能看出层级。
- 侧栏点上级目录只展开或收起，不再自动选中第一个下级菜单。首页这类自带页面的上级仍进入本页。
- 全量实例/任务运维列表对 `admin` 超管豁免：按账号识别超管，账号 claim 兼容 `sub` / `unique_name`，不再因身份标记未认证而误拦。
- 消息中心复用「我的通知」收件箱：`SysNotice` 增加分类、跳转与去重键，登录后铃铛显示未读；待办按动作批写入并经 `/hubs/message` 实时推送，抄送、@提及与公告发布同样进收件箱。乙在甲发起请假后无需刷新即可看到 Toast，点开进入办理壳。system 域需在 `/dev/dbinit.html` 增量补列。
- 我的已办按设计稿改成页头搜索、四格统计、状态筛选和横向卡片；可按标题/单号/申请人检索，并按已完成、处理中、已逾期、本月完成过滤。办理详情仍走现有打开方式，翻页栏可切回表格。
- 我的待办改为方案 A：顶部统计全部/即将超时/已超时/今日已办，卡片流展示优先级、节点和时限；卡片走 `vclist` 卡片模式，翻页栏可切回原表格。办理仍进入现有办理页。
- 清空 oa-demo 设计稿里的重复流程定义与运行实例，按当前模板 XML 重新种子化；种子按 ProcessId 与 ProcessCode 幂等，避免再插入克隆。逻辑模板 ProcessId 对齐种子 GUID，引用子流程绑定改为子件 ProcessId。
- 发起页改为左栏选流程/填表、右栏发起设置；后继选人改用已选办理人面板（分组/单位/权重按人编辑），无预选节点时不再占一块空卡片。
- 选人预览把旧 Mode 名 `ApproverPick` / `StarterPick` 当作空 Scope，已发布图仍写这些 type 时选人器不再报 `AssigneeTypeUnregistered`。
- 启动与种子会把存量图里的 `ApproverPick` / `StarterPick` 改写成 `selectModel=Pick` / `Preselect`；缺 `selectModel` 的下一岗不再在发送时抛 `AssigneeSelectModelInvalid`。
- 待办办理页拆成办理壳：顶栏压缩、摘要收到节点旁提示；流程图悬停可看本节点办理轨迹。业务 FormBind 仍挂在审批详情。
- 个人待办/已办分页带当前登录 `UserId`；任务管理全量待办改走 `QueryReadyTasksMonitorPaged`，避免引擎因空 `UserId` 拒绝个人 Inbox 查询。
- 发起、办理同意、跳转、退回与运维弹窗按主办/协办/知会 Pick 槽分席选人并打 `AssigneeRole`。人工岗即使名单为空也写入下一跳 `activityId` 键；无槽位旧节点仍走单席选人，提交时主办打 `0`。读流程文件或解析 Pick 槽失败时打日志。
- 创作工作台首页按设计稿收口：左栏改为窄栏、靛蓝品牌标和选中态，欢迎卡按内容高度展示；统计卡和底部看板不再被门户格拉高，首页也不再出现保存与拉伸手柄。
- 左栏展开二级菜单时，父级目录保持深色文字，只有当前选中项用白字叠在靛蓝底上。
- 首页欢迎卡右上角改为大面积弱光，像早上阳光透过玻璃窗洒进来，不再聚成一团亮斑。
- 左栏展开二级菜单时，对应一级目录加上淡色底，方便看出当前打开的是哪一组；底色比悬停更深一档。
- 左栏当前选中项的上级目录文字加粗，层级路径更清楚。

## [1.0.6] - 2026-12-23

### 场景

- **S45**：撤回后断言离开待办与活动为 `Withdrawed`。**S08**：退回离开席仍为 `SendBacked` / `Sendbacked`。场景 Host 增加 `leftSeats` 终态核对。
- **C01**、**S18**：加签人办完后原人待办 `TaskId` 与加签前相同（嵌套层内层发起人同样重开原号）。
- **S32**：委派交回后原人待办 `TaskId` 与委派前相同。

- 新增 **S82 并行主办协办**：设计期预配主办与协办后同时出待办；协办不能推进；全部主办办完后协办待办关闭并自动进入下一岗。
- 新增 **S80 并行抢办**、**S81 串行抢办**：同一节点任意一人直接通过后，旁人或后续办理人待办关闭，流程自动进入下一岗。
- 新增 **S79 并行办理**：同一扁节点甲乙同时收待办；甲先办完仍等乙；乙办完后自动进入下一岗。
- 新增 **S77 并行加权票签**、**S78 串行加权票签**：同一节点多人按不同权重投票，同意权达到 60% 后关闭剩余待办并自动进入下一岗。
- 场景 Host 的 actor 支持可选 `weight`，写入 `Performer.Weight`。
- **S50** 扩成串行会签全路径：按顺序出待办，全部办完后自动进入下一岗。
- **S46** 扩成跳转全路径：三岗直线上可越过中间岗、回跳已过岗、再落到指定岗，源岗待办关闭、目标岗出待办。
- **S49** 扩成强制结束全路径：双岗跑到二审后终止，打开待办清零，再办失败；随后返签重开最后已办人工岗，并可再办结。
- **S42**、**S48** 扩成取消/作废后返签全路径：二审办理中结束实例后，最后已办人工岗可返签重开并再办结。
- **S54** 扩成复活全路径：双岗办结后返签只重开最后人工岗，再办后再次完结；运行中返签与办结后强制结束被拒绝。
- 办理动词解说：返签前提改为已结束（办结/终止/取消/作废），挂起仍走恢复。
- **C01**、**S03**、**S10**、**S18** 扩成加签四型全路径：双岗上完成加签开始、被加签发送、原始人办理后进入下一岗再办结。
- 新增 **H11–H16**：Close / Jump / Resend 终态、Gate Kit 与 SignId 办理人、任务 Cancelled / Entrusted、返签 `OnReversed`。
- **S47**：打开待办改按实例扫 Waiting/Reading，不再只看 Ready/Running 活动。
- 新增 **H17–H24**：`OnTaskReopened`、子流程 Start Gate 校验拒绝、抄送 `Copyto`、活动办结真实动词、Withdraw / SendBack 成功 Hook、Delegate Entrusted 的 Operation、Resend 到 End。
- **H17**：`TaskCreated` 计数钉住重开不再记 Created。**H20**：人工岗 Completed 带本岗 `TaskId`，End 的 Completed 不带上一岗 `TaskId`。新增 **H25**：走进嵌套子流程后，子岗 Created 的 `processId` 取该实例自己的流程键。
- **H16**：返签后实例 `status=running`，并断言结束时间为空。场景 `expect.processInstance` 支持 `endedDateTimeEmpty`。
- 场景 Host 支持可选伴随流程定义；引用子流程场景先落子件再绑父件 `subId`。新增 **H26**：走进引用子流程后，子岗 Created 的 `processId` 等于场景覆写后的子件流程键，且不等于父流程键。
- **H26**：同时钉住子件 Start Gate 与 `OnProcessStarted` 的 `processId` 为子件键。**H12**：Jump 到 End 时活动 Completed 的 Operation 为 `Jump`。ProcessStatus 探针补记 `processId`。
- **H26**：子件 Start Gate、`OnActivityCreated` 与 `OnProcessStarted` 同时钉住 `processCode` 为子件码 `SEED_REF_CHILD`（父件为 `SEED_REF_PARENT`）。Scene / Gate / ProcessStatus 探针补记 `processCode`。
- **H26**：子件 `Start_1` 的 `OnActivityCompleted` 钉住 `processCode=SEED_REF_CHILD`。Scene 增订 `OnActivityReady`。子岗首次打开走 Created，不发 Ready。
- 新增 **H27**：嵌套子流程子岗办完、父仍 running 时，审批门面 `BizFinish` 次数为 0。探针记业务回写，不记引擎 `OnProcessCompleted`。
- 场景 Host 增加 `copyto` 动词，走 `SailCopytoService.CreateMany`。
- 场景覆盖计数：engine **85** / bizhooks **27** / xUnit **501**。

### 测试

- 引擎单测补动作批拆 PI、旧 Outbox 平铺 payload、单条适配器拆包、parked EndType 重开门禁，以及 `CommitOnSuccess` 提交前收批。parked 重开 CAS 现同时断言清空 `DueAt` 与 `ReadAt`。
- 审批门面单测：子实例 Completed 不调 Handler；主实例 Completed 仍走 `OnFinish`。
- 引擎单测补 `Collaborate_Rate06_Weight06_Is_Passed`，钉住 `completeRate=0.6` 且同意权恰好 `0.6` 时应判定通过。
- 回写 Mapper 单测补 Close 到 End 不去重 Finish、返签 Running → Reverse。

### 文档

- 新增 [`doc/audit/done/审计-钩子事件体系二次扫描-2026-12-23.md`](./doc/audit/done/审计-钩子事件体系二次扫描-2026-12-23.md)：核对上次钩子拍板落地，bizhooks H01–H16 通过。§9 已拍板：拆 `OnTaskReopened`、活动 Hook 填真实动词、活动码定位不到留空、新增 `FlowOperation.Copyto`。
- 钩子 / 事件产品文档按 2026-12-23 拍板改写：生命周期、事件教程、回调设计、待办推送、抄送、办理动词解说、OA 命令手册、审批门面与回写、会签 VoteSubmit、限时盖章、技能包与能力包样例。扫描审计 §1–§8 仍保留当时源码事实。
- 钩子拍板已落到代码与探针。产品专题、教程、技能包与 OA 样例说明状态改回已落地。二次扫描文首改为代码已按 §9 落地，§1–§8 仍保留扫描当时的源码事实。场景覆盖面计入 H17–H25。
- 钩子回调审计 §8–§9 已按拍板落地。回写专题、事件教程、回调设计与 Completing 白名单已改到现行口径：Gate Kit、SignId 办理人、任务新事件、kit 重载不发 Tx、空转枚举、Close 到 End 走 Finish。
- 创建 Hook 文档改到 Insert 之后调用；全局注册须 `Match=All`，按流程收窄才用 Whitelist + 名单。回写专题 §7.1 与标题/业务字段专题同步。
- 创建 Hook 现行注释与限时、事务一致性、动作骨架口径改到 Insert 之后、同事务 Update。回写专题补：子流程实例 `OnProcessCompleted` 不触发 `OnFinish`。
- 新增 [`doc/sail/特性说明-生命周期.md`](./doc/sail/特性说明-生命周期.md)：流程实例、节点、待办的状态与流转，以及对应钩子和枚举。
- 生命周期说明按现行运行路径校正：撤回与退回离开席写 `SendBacked`/`Sendbacked`；到 End 时 `OnProcessCompleted` 先于动词成功 Hook；Cancel 不写结束时间；级联范围、串行子流程挂起一并写清。钩子口径随后按 2026-12-23 拍板改到目标契约并已落地。[专题-节点实例与任务](./doc/sail/theme/专题-节点实例与任务.md) 同步标明 Withdrawed 为枚举保留。
- 撤回与退回执行层落态已分开：生命周期说明、节点专题与 OA 命令链路按 Withdraw 写 `Withdrawed`、SendBack 写 `SendBacked`/`Sendbacked`。
- 待办推送 / 回调与事件 / 副作用可靠性补动作批 `ITasksNotifier` 与 `ITaskNotifys` 对照。
- 改签、委托代办改为前加签尽席与委派交回重开原 `TaskId`，并点火 `Reopened` 而非 `Created`。拍板后 Hook 为 `OnTaskReopened`。
- 引擎更新日志放到 [`doc/CHANGELOG.md`](./doc/CHANGELOG.md)。

### Demo

- **OA Demo**：进度回写订 `OnTaskReopened` / 取消 / 转出 / 返签 / Jump / Resend；`VoteSubmit` 旁路与 Approve 同等进 `OnConsent`；超时盖章与调试/文件日志/Extra HTTP 订重开事件。重开盖章从当前可办时刻重算并覆盖 `DueAt`。
- **OA Demo**：标题/流程编码与全局时限两处创建 Hook 显式 `Match=All`，对齐 Whitelist 空名单不命中。样例注释改到 Insert 之后、同事务 Update。
- 场景调试 Hook 增订 `OnTaskReopened` / `OnTaskCancelled` / `OnTaskEntrusted`。
- **OA Demo**：运维弹窗任务态补 `8` 已撤销、`9` 已退回、`32` 已关闭、`48` 已取消。
- **OA Demo**：发起页组合（收款等业务发起对话框与开始门闸）、办理页流程进度展示、CRM 产品与分类维护。Host 挂上抄送 Notifier。
- **ERP Demo**：修正流程启动与业务单据接线，发起、办理与库存过账按单据走通。

## [1.0.5] - 2026-12-19

与引擎 NuGet **1.0.5** 同期的仓库基线。此后场景、Demo 等主要功能点从本节之上的 `[Unreleased]` 起记。
