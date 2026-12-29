<p align="center">
  <img src="./branding/sailflow-logo.svg" alt="sailflow" width="128" height="128" />
</p>

<h1 align="center">sailflow</h1>

<p align="center"><b>插件式 · 可插拔 · 多数据库 · .NET 6 / 8 / 10</b><br/>工作流引擎</p>

> **致敬 [Slickflow](https://github.com/besley/slickflow)**  
> 本仓库基于开源工作流引擎 [Slickflow](https://github.com/besley/slickflow) 二次改造而来。感谢 Besley / 杭州砺工科技及社区的贡献。原项目采用 MIT 协议，源授权说明见 [NOTICE](./NOTICE)。此后持续独立演进，不再同步上游源码。

## 简介

sailflow 为业务流程自动化提供底层支撑。引擎按 **pure / ext / biz** 分层，宿主用 `UseXxx` 按需挂载算人、表单、规则、消息、归档等能力；办理命令覆盖中国式 OA 常见动词，多人离开、下一跳路由、Gate / Hook / Notifier 与存储插槽可单独扩展。样例宿主 `samples/demos/oa` 把设计、发起、待办与监控接到同一套引擎契约上，场景套件用 SQLite 直调引擎核对运转终态。

**引擎包 1.0.7**（2026-12-29 本地包）。能力基准见 [doc/sail](./doc/sail/README.md)；宿主 Agent 接入见 [doc/skills](./doc/skills/README.md)。

（一）流程引擎

引擎以 `SailClient` 建环境，经 `WorkflowService` 发起、推进、退回、跳转与关闭实例。BPMN 扩展前缀为 `sf:`，覆盖参与者、表单、会签、通知与办理人配置。用户任务在创建前走待办人管道算人，办结时按 Leave 判定能否离开节点；网关、自动节点、子流程与消息 / 信号 / 定时捕获由 Mediator 执行。同步命令长期保留，Hook 可走同步或 Outbox 异步 Drain。查询侧提供下一跳树、上一跳候选、任务视图，以及分页待办 / 已办 / 实例。

（二）流程设计与办理壳

样例宿主提供图形化流程设计：拖拽开始、审批、网关、自动节点与结束事件，配置办理人、离开规则、连线条件与节点策略。办理页按节点码表露出通过、驳回、退回、加签、转办、沟通、抄送等按钮；待办、已办、抄送箱与监控由宿主聚合。引擎不内置门户，也不把工作台菜单下沉为内核 API；宿主组合 `GetTaskView`、下一跳与字段权即可形成办理页。产品壳见宿主仓 **sleveen-admin**。

（三）事项运行与扩展

事项运行围绕当前待办、已办与管理动作展开。加减签、认领、催办、委托时段、节点超时由引擎命令或宿主 Filter / Job 落地。业务系统经 Gate 拦截、Hook 回写、Notifier 推送接入；组织主数据走 Lookup，引擎不内置组织中台表。冷热归档与分表按需挂载，热路径默认只碰热表。

## 开源与安装

推荐宿主入口：

```bash
dotnet add package sailflow.biz --version 1.0.7 --source ./release
```

只要引擎骨架用 `sailflow.pure`；可选实现层用 `sailflow.ext`。包说明与打包步骤见 [packfile/readme.md](./packfile/readme.md)。未推送到 nuget.org 前，从仓库根 `release/` 取包。从 1.0.6 升级见 [`doc/sail/sql/2026-12-29-1.0.6-to-1.0.7.sql`](./doc/sail/sql/2026-12-29-1.0.6-to-1.0.7.sql)。

更新日志分两份：纳入 NuGet 打包的引擎改动记入 [doc/CHANGELOG.md](./doc/CHANGELOG.md)；场景、Demo 等其余主要功能点记入 [CHANGELOG.md](./CHANGELOG.md)。

## 源码目录

```text
src/core/pure -- 引擎骨架与契约（禁止重型 NuGet）
 ├── basis -- mooSQL 数据访问
 ├── baseHub -- 资源与表单枢纽
 ├── engine -- 命令、Mediator、存储契约
 ├── assignee -- 待办人管道
 ├── join -- 并行汇聚
 ├── runtime -- 默认运行时扩展
 └── AI -- AI 节点契约
src/core/ext -- 可替换实现与重依赖
 ├── form / action / msg / bizRule / resource / localize / data
 └── graph -- 图能力（不进正式三包）
src/biz -- 产品组合根
 ├── host -- UseBiz* 默认门面
 ├── query -- 待办 / 已办 / 实例分页
 ├── docs -- 文档输出
 └── AI -- AI 实现
samples/ -- 可运行宿主（miniapi / oa / aspmvc）与 hooks 写法
tests/ -- 场景运转、单元契约
doc/ -- 能力基线、OA 专题、接入教程、宿主 Skill
branding/ -- Logo 与品牌资源
packfile/ -- NuGet 打包说明
```

## 逻辑架构

1. 引擎分为办理命令面与运行内核。命令面面向宿主办理条；内核负责算人、离开、下一跳与图执行。
2. 引擎需要宿主提供用户、组织与鉴权。Lookup 未接时，组织相对、职务相对等算人策略无法取到真实办理人。
3. 引擎面向 OA 办理，也面向业务系统接入：Gate 拒绝走校验通道，Hook 回写业务状态，Notifier 推送待办。

```text
Host 办理壳 / 业务系统
        │ WorkflowService / Query
        ▼
Gate → 动作骨架 → Hook / Notifier
Assignee（Resolve → Filter → Leave）· NextStep
Mediator 图执行 · IStorage · 同事务 kit
        │
        ▼
mooSQL → 业务库 / 引擎库
```

## 功能架构

1. 办理条按钮由节点码表配置后形成；Leave 五型是模式，不是按钮。
2. 待办人管道分算人与离开两维；业务可用 string Type 注册或覆盖策略。
3. 下一跳路由由 Prepare、条件判定与 Filter 组成，预览与发送共用同一套出口。
4. 表单、规则、脚本、消息、语言包、归档均以 `UseXxx` 显式启用；只引用程序集而不启用，插槽保持为空。
5. 抄送走产品通道，不进审批票数；沟通建参与者待办并锁定源办理人，直至阅办或收回。
6. 节点超时、时段委托、同人跳过由宿主盖章与 Job 消费；引擎提供时钟字段与被代办调用的流转命令。

## 部署说明

1. 引擎以 NuGet 包嵌入 .NET 宿主，也可在样例中按 ASP.NET Core 单体运行。
2. 数据访问经 mooSQL，方言与连接由 `UseDatabase` 声明；引擎库与业务库可分离。
3. 样例 OA 宿主默认需人工执行库表初始化，不在请求路径自动 DDL。
4. 场景回归使用仓库内 SQLite。

## 后端技术选型

| 序号 | 依赖 | 版本 | 说明 |
|------|------|------|------|
| 1 | .NET | 6 / 8 / 10（工程另含 net11.0） | 同仓多靶 |
| 2 | mooSQL.Ext | 8.2.1.18 | 多数据库访问 |
| 3 | Newtonsoft.Json | 13.0.4 | 序列化 |
| 4 | IronPython | 3.4.1 | 脚本动作（ext） |
| 5 | RabbitMQ.Client | 6.8.1 | 消息队列（ext） |
| 6 | NRules | 1.0.4 | 业务规则（ext） |
| 7 | Microsoft.Extensions.* | 随目标框架 | 配置与日志抽象 |

## 前端与样例选型

| 序号 | 依赖 | 说明 |
|------|------|------|
| 1 | Vue 3 + Vite | 样例 OA 前端 |
| 2 | Element Plus | 管理端组件 |
| 3 | vue-bpmn | 流程图形设计 |
| 4 | TypeScript | 前端工程 |

## 数据库选型

| 序号 | 工具 | 说明 |
|------|------|------|
| 1 | SQL Server / MySQL / PostgreSQL / SQLite 等 | 经 mooSQL 方言切换；场景测试固定 SQLite |
| 2 | 引擎运转表 | 定义、实例、活动、待办、轨迹、变量 |
| 3 | 宿主产品表 | 抄送、委托、超时作业等由 Host 建表 |

## 引擎办理特点

口径：单人签收的「拒签 / 撤销签收」按现有驳回 / 退回办理，不另做两段式承办。委托日期范围、过期任务、同人跳过由宿主套件覆盖。

| 序号 | 特点名称 | 特点描述 |
|------|----------|----------|
| 1 | 串行办理 | 一个流程节点，多人按顺序依次收到待办，全部办完后进入下一节点 |
| 2 | 并行办理 | 一个流程节点，多人同时收到待办，全部办完后进入下一节点 |
| 3 | 或行办理 | 一个流程节点，无论串行或并行，任意一人办完即离开并进入下一节点 |
| 4 | 票行办理 | 一个流程节点，多人按权重投票，达设定比例（如 60%）后进入下一节点 |
| 5 | 单人签收 | 或签节点支持多人同时接到任务，一人认领后旁人待办关闭；拒签按驳回，撤销签收按退回 |
| 6 | 主协办 | 并行节点可分主办、协办、知会；只有主办办结后才推进节点 |
| 7 | 子流程 | 主流程可挂子流程，主、子流程独立办理，子件办结不误触父流程业务回写 |
| 8 | 自动执行 | 支持 Script / Service 等自动节点，以及 `approveType` 自动通过后进入下一节点 |
| 9 | 加减签 | 支持在当前节点增加或减少办理人；加签分前加签、后加签、并加签 |
| 10 | 抄送 | 在办、办结后均可抄送，允许对同一实例重复抄送；抄送不产生审批待办 |
| 11 | 重定位 | 支持将当前实例跳转到指定节点 |
| 12 | 委托 | 支持单笔委派，以及按时段把岗位事项交给代理人办理；窗外不生成代理人待办 |
| 13 | 催办 | 支持对在办岗位催促通知，不改变待办状态 |
| 14 | 退回 | 支持退回上一岗发送人，也可退回申请人待办岗 |
| 15 | 收回 | 下一手尚未办理时，发送人可撤回并重新办理 |
| 16 | 特殊办结 | 支持在当前节点直接关闭实例，中间岗亦可办结 |
| 17 | 过期任务 | 节点可配置到期时间；到期后由宿主作业提醒、自动同意或自动拒绝 |
| 18 | 恢复待办 | 支持将已办结实例返签，重开最后已办人工岗 |

## 引擎功能

| 序号 | 功能名称 | 功能描述 |
|------|----------|----------|
| 1 | 插件挂载 | 一项能力对应一个 `UseXxx`，启用、建表、注册钩子内聚在扩展内 |
| 2 | 分层发包 | `sailflow.pure` / `ext` / `biz` 三包；重依赖只出现在 ext |
| 3 | 办理动词 | 通过、驳回、退回、返送、加签、减签、转办、委派、沟通、抄送、撤回、跳转、关闭等 |
| 4 | 待办人策略 | 自选、固定人、发起人、上一发送人、回调、表达式、职务相对、单位映射等 |
| 5 | 多人离开 | 会签、或签、抢办、组抢办、组会签、队长；支持否决策略与票签 |
| 6 | 分支条件 | XOR / Or / And 网关，连线条件、默认支、优先级与下一跳 Filter |
| 7 | 统一查询 | 待办、已办、任务视图、下一跳、上一跳、实例分页 |
| 8 | 事件回调 | Gate 拦截、Hook 生命周期、Notifier 待办通知，支持 Outbox |
| 9 | 表单插件 | 流程节点绑定表单定义与字段，办理页由宿主编排 |
| 10 | 自动节点 | Script、Service、规则、AI 节点，办完后继续前进 |
| 11 | 消息与信号 | 消息启动、中间捕获、信号广播、定时 / 条件开始 |
| 12 | 子流程 | 嵌套子流程与引用子流程，主子实例键分离 |
| 13 | 委托代批 | 委托窗内委托人与代理人同时待办，计权链可追溯 |
| 14 | 限时作业 | 宿主盖章 `DueAt`，到期提醒或代办；引擎不内置 SLA 解释器 |
| 15 | 同人跳过 | 办理人与发起人相同时，可由节点策略配置自动通过 |
| 16 | 业务回写 | 审批门面按业务键回写 Finish / Aborted，与待办推送分离 |
| 17 | 分表归档 | 冷热分离、按年冷表、热侧白名单分表，默认关闭 |
| 18 | 场景门禁 | 场景包核对表终态与钩子账本；功能改进后须跑通全部套件 |

## 核心能力一览

| # | 能力 | 一句话 |
|---|------|--------|
| 1 | **插件式架构** | StartUp / `UseXxx` 挂载注册，扩展能力与灵活度拉满 |
| 2 | **清晰分层** | pure / ext / biz 职责分明，重量级依赖可插拔替换 |
| 3 | **数据库适配** | 依赖 **mooSQL**，轻松适配各类数据库 |
| 4 | **多框架兼容** | 目标框架 `net6.0;net8.0;net10.0;net11.0` 同仓多靶 |
| 5 | **能力全面插件化** | 表单、文档、配置、规则、语言包、消息与事件均可按需挂载 |
| 6 | **中国式 OA 动词** | 通过 / 驳回 / 退回 / 加签三型 / 转办 / 沟通 / 抄送…引擎齐，办理条可对号 |
| 7 | **待办人插槽** | 内置多种策略 + 业务策略管道，奇葩算人场景也能接 |
| 8 | **事件与回调** | Gate / Hook / Notifier，同步 / 异步 / Outbox 多场景插槽 |
| 9 | **强化分表策略** | 冷热归档、按年冷表、热侧白名单分表，运维不再困难 |
| 10 | **示例与 Demo** | 多种插件样例，`UseXxx` 增强即用 |

### 1. 插件式架构 · StartUp 式挂载

对齐 ASP.NET Core 的「能力包启用」心智：一项可开关能力 = 一个 `UseXxx`。在 `SailClientBuilder` 上链式声明，启用判定、建表、注册 Hook/Notifier 均内聚在扩展内部。

```csharp
var client = SailClient.CreateBuilder(configuration)
    .UseDatabase(...)
    .UseBizAssignees()
    .UseBizRules()
    .UseBizMsg()
    .UseBizLocalize()
    .UseSailData()          // 归档 / 分表 / 日志 Sink
    .AddHook(...)
    .Build();
```

构建期 `builder.UseXxx` 与构建后 `client.useXxx` 双轨并存；宿主也可自写能力包扩展，与引擎管道同一套语言。详见 [最佳实践-宿主能力包UseXxx.md](./doc/sail/最佳实践-宿主能力包UseXxx.md)。

### 2. 分层清晰 · 重依赖可拔插

```text
Host  →  biz（组合根 / UseBiz*）
           →  core/ext（可选实现 + IronPython / RabbitMQ / NRules …）
                 →  core/pure（引擎骨架 + 契约，禁止重型 NuGet）
                       →  mooSQL
```

- **pure**：流程语义、管道骨架、跨切契约  
- **ext**：可替换实现；重依赖只允许出现在此层  
- **biz**：产品默认门面（`UseBizJson` / `UseBizAssignees` …）

仅引用程序集而不 `UseXxx`，插槽仍为空——显式启用，避免隐式拖入重依赖。详见 [架构设计-项目依赖与分层.md](./doc/sail/架构设计-项目依赖与分层.md)。

### 3. 强化的数据库适配

数据访问经 **mooSQL**（`sailflow.basis`），方言与连接可配，便于在 SQL Server、MySQL、PostgreSQL、SQLite 等库间切换。Schema 初始化、业务库与引擎库分离均可由宿主 `UseDatabase` / `UseSchema` 声明。

### 4. .NET 6 / 8 / 10 兼容

核心与扩展包统一多靶：`net6.0;net8.0;net10.0;net11.0`。宿主可按现网运行时选型，无需为版本分裂维护多份引擎源码。

### 5. 横切能力全面插件化

| 能力 | 代表扩展 | 落点 |
|------|----------|------|
| 表单 | `UseForm` | `sailflow.form` |
| 文档输出 | biz.docs | `sailflow.biz.docs` |
| 配置 / Schema | `UseSchema` | biz 组合根 |
| 业务规则 | `UseBizRules` / `UseBizRuleEngines` | `sailflow.bizRule`（NRules） |
| 语言包 | `UseLocalize` / `UseBizLocalize` | `sailflow.localize` |
| 消息队列 | `UseBizMsg` / `UseRabbitMq` | `sailflow.msg` |
| 脚本动作 | `UseBizAction` | `sailflow.action`（IronPython） |
| 数据生命周期 | `UseSailData` / `UseBizData` | `sailflow.data` |
| AI 节点 | `UseBizAI` | `sailflow.biz.AI` |

### 6. 中国式 OA 办理动词

把办理台上常见按钮收成引擎可复用命令；码表 Id 与 `*Process` 一一对应。图例：**默认开** = 办理条默认露出；**默认关** = 引擎齐，节点 / 宿主显式打开；**引擎齐** = 有命令，产品按钮暂缓。

#### 日常办理（默认开）

| 动词 | 码表 Id | 引擎命令 | 一句话 |
|------|---------|----------|--------|
| 通过 / 同意 | `Approve` | `RunProcess` | 办结本票，按图推进（出不出节点看 Leave） |
| 驳回 | `Reject` | `RejectProcess` | 不同意；落点由设计期 `RejectMode` 决定 |
| 退回 | `SendBack` | `SendBackProcess` | 打回修改；目标 × 再发送两维正交 |
| 加签（前 / 后 / 并） | `SignForward` | `SignForwardProcess` | 办理中临时插人，不改流程图 |
| 减签 | `RemoveAssignee` | `RemoveAssigneeProcess` | 多人节点拿掉未办完的人 |
| 认领 / 承办 | `TakeOn` | `TakeOnProcess` | 或签（Race/GroupRace）独占；旁关他人或同组，**不推进** |
| 转办 | `Transfer` | `TransferProcess` | 本节点交人，**不还回** |
| 沟通 | `Consult` | `ConsultProcess` | 征询参与者；源待办硬锁至阅办/收回 |
| 阅办 | `Acknowledge` | `AcknowledgeProcess` | 被沟通人关闭自己的沟通待办 |
| 收回沟通 | `RecallConsult` | `RecallConsultProcess` | 发起人取消未反馈的沟通 |
| 抄送 | `Copyto` | Host `WfCopyto` | 知会，不进审批票数 |
| 撤回 | `Withdraw` | `WithdrawProcess` | 已办侧收回上一步 |
| 重发 / 返送 | `Resend` | `ResendProcess` | 退回后按规则再送（常「返送退回人」） |
| 跳转 | `Jump` | `JumpProcess` | 管理态跳到指定活动 |
| 关闭 | `Close` | `CloseProcess` | 管理向正常结束实例 |

#### 改签 / 管理向（默认关，可开）

| 动词 | 码表 Id | 引擎命令 | 一句话 |
|------|---------|----------|--------|
| 普通加人 | `AddAssignee` | `AddAssigneeProcess` | 扁节点追加主办；≠ 并加签 |
| 协办 | `AddAssist` | `AddAssistProcess` | 扁节点追加协办席；不锁主办；≠ 沟通 |
| 知会 | `AddInform` | `AddInformProcess` | 扁节点追加知会席；不锁主办；≠ 抄送 |
| 委派 | `Delegate` | `DelegateProcess` | 代办完**自动回转**原人；≠ 转办 |
| 改派 | `ChangeAssignee` | `ChangeAssigneeProcess` | 管理态差量换当前节点名单 |
| 催办 | `Urge` | `UrgeProcess` | 提醒，不改待办状态 |
| 终止 | `Terminate` | `TerminateProcess` | 强行结束运行实例 |
| 作废 | `Discard` | `DiscardProcess` | 作废实例；≠ 关闭 / 终止 |
| 修订 | `Revise` | `ReviseProcess` | 修订类路径，按场景开启 |
| 反转 | `Reverse` | `ReverseProcess` | 回转类路径；≠ 退回 |

#### 生命周期（引擎齐，码表暂缓）

| 动词 | 引擎命令 | 说明 |
|------|----------|------|
| 挂起 / 恢复 | `SuspendProcess` / `ResumeProcess` | Lifecycle 族；产品按钮暂缓 |
| 取消 | `CancelProcess` | Lifecycle 族；产品按钮暂缓 |
| 发起 | `StartProcess` | 发起页能力，不是任务办理条按钮 |

#### 办理模式（非按钮）

会签 / 或签 / 抢办 / 顺序会签是节点 **Leave**，不是办理条键：`Race` · `Collaborate` · `GroupRace` · `GroupCollaborate` · `Captain`。

**选型口诀：** 不还回 → 转办；要还回 → 委派；管理换名单 → 改派；临时插人 → 加签；或签先锁人 → 认领；知情 → 抄送；征询 → 沟通。

简单流转初测（通过 / 加签三型 / 转办 / 沟通 / 驳回 / 退回 / 返送）已通；网关叠用与边界场景仍在清单上。详解：[解说-OA动词齐备与初测.md](./doc/helps/解说-OA动词齐备与初测.md) · [解说-办理动词.md](./doc/helps/解说-办理动词.md) · [特性说明-中国式OA审批要素.md](./doc/sail/特性说明-中国式OA审批要素.md)。

### 7. 强大的待办人插槽

独立包 `sailflow.assignee`：用户任务「谁来办 / 办完能否离开」走统一管道。

- **Resolve**（创建待办前算人）× **Leave**（流出判定）两维正交  
- 内置多种策略（自选、角色组、单位映射、职务相对、抢办 / 协办 / 队长 …）  
- 业务以 **string Type** 注册或同码覆盖，**禁止**改 AIM/Mediator 堆分支  
- 宿主主数据经 Lookup 钩子接入，引擎不塞组织中台 schema

详见 [特性说明-待办人管道.md](./doc/sail/特性说明-待办人管道.md)。

### 8. 事件特性 · 回调强化

Gate（校验拦截）/ Hook（生命周期副作用）/ Task Notifier（待办通知）三线分离；支持同步执行、异步 Outbox Drain，以及委托与 class 并存的注册形态。宿主一项能力一个 `UseXxx`，开关与建表内聚。使用教程见 [doc/helps](./doc/helps/README.md)；设计论证见 [特性设计-回调与事件.md](./doc/sail/特性设计-回调与事件.md)。

### 9. 强化的分表与归档策略

面向「十万发起 / 年」级运维场景，冷热分离与分表可配、默认可关：

- **热路径**只碰热表，引擎推进 / 待办无需附带路由负担  
- **冷表按年**（`*_hist_YYYY`），预留冷库连接  
- **热侧白名单分表**（轨迹 / 变量按流程定义，默认关）  
- 引擎日志契约化，默认 Sink 的库位置与分表粒度可配  
- `UseDataLifecycle` / `UseSailData` / 立即归档 Hook 等按需挂载

详见 [分析-流程运转表存储与分表策略.md](./doc/sail/talk/分析-流程运转表存储与分表策略.md)。

### 10. 多种示例 · 轻松 UseXxx 增强

仓库内置 Gate / Hook / Notifier 等样例（如财务预发送 Gate、聚合 Hook、HTTP 待办通知），biz 层提供默认 `UseBiz*` 门面；宿主可复制能力包模板自建插件。用户指南见 [doc/helps](./doc/helps/README.md)；设计与进度见 [doc/sail](./doc/sail/README.md)。

## 场景运转测试

仓库根 [`tests/`](./tests/README.md) 集中全部测试面。功能改进后必须跑通全部场景套件：

```bash
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --all-suites
```

单套件 / 场景 xUnit / 单元：

```bash
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --suite engine --all
dotnet test tests/scenario/sailflow.scenario.tests
dotnet test tests/sailflow.engine.tests/sailflow.engine.tests.csproj -f net8.0
```

覆盖矩阵见 [tests/doc/14-场景覆盖面.md](./tests/doc/14-场景覆盖面.md)。

## 本地体验

样例 OA 宿主：

```bash
dotnet run --project samples/demos/oa/backend/core/SleveenAdmin.Web.Api/SleveenAdmin.Web.Api.csproj
cd samples/demos/oa/web && npm install && npm run dev
```

库表初始化走 `/dev/dbinit.html`，仓库默认不自动建表。最小接入样例见 `samples/demos/miniapi`。

## 文档专区

| 序号 | 名称 |
|------|------|
| 1 | [引擎能力基线](./doc/sail/特性说明-引擎能力基线.md) |
| 2 | [全功能地图](./doc/sail/目录-全功能地图.md) |
| 3 | [能力成熟度](./doc/sail/目录-能力成熟度.md) |
| 4 | [中国式 OA 审批要素](./doc/sail/特性说明-中国式OA审批要素.md) |
| 5 | [待办人管道](./doc/sail/特性说明-待办人管道.md) |
| 6 | [回调与事件](./doc/sail/特性设计-回调与事件.md) |
| 7 | [办理动词解说](./doc/helps/解说-办理动词.md) |
| 8 | [OA 专题索引](./doc/sail/OA/README.md) |
| 9 | [用户指南](./doc/helps/README.md) |
| 10 | [宿主接入 Skill](./doc/skills/sailflow-host/SKILL.md) |
| 11 | [场景覆盖面](./tests/doc/14-场景覆盖面.md) |
| 12 | [引擎更新日志](./doc/CHANGELOG.md) |

## License

本仓库采用 [MIT License](./LICENSE) 开源。`LICENSE` 同时保留上游（Hangzhou Ligong Technology Co., Ltd.）与本仓库（sleveen / sailflow contributors）版权声明。溯源与改造说明见 [NOTICE](./NOTICE)。

**分支版本锁定（上游溯源）：** `Slickflow.Engine` **3.5.0** · **MIT**

## 交流

使用、接入与问题讨论欢迎加入 QQ 群：**1136827617**。
