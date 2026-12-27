# 专题 · 流程 ID 语义

> 状态：**已落地**（2026-11-10 拍板；D4 主键语义化、D3 时间排序、D1 子流程钉行与升版确认均已接线）  
> 用途：把流程相关 string 键按生命周期层分清。回答「`ProcessId` 是不是实例 Id」「定义行主键叫什么」「办理该传哪个键」「子流程 `subId` 钉哪一层」。  
> 范围：定义 / 运转 / 人员组织 / 业务挂接四层键，以及命令袋、设计器、子流程绑定的传参对照。不含发号算法（见发号契约）、不含 `biz*` 字段字典（见业务接线）。  
> 关联：  
>
> - 发号：[专题-主键与设计键发号契约.md](./专题-主键与设计键发号契约.md)  
> - 业务挂接：[特性说明-业务接线.md](../特性说明-业务接线.md) · [专题-流程实例标题与业务字段.md](./专题-流程实例标题与业务字段.md)  
> - 节点与待办：[专题-节点实例与任务.md](./专题-节点实例与任务.md) · [专题-Task办理主体.md](./专题-Task办理主体.md)  
> - 轨迹主键：[专题-轨迹.md](./专题-轨迹.md)  
> - 拍板归档：[audit/done/审计-流程ID自增转string对齐-2026-11-10.md](../../audit/done/审计-流程ID自增转string对齐-2026-11-10.md)

---

## 0. 结论先行

| 项 | 口径 |
|----|------|
| **类型** | 流程定义 / 实例 / 活动 / 待办 / 轨迹及相关 FK 均为 `string`。行主键 `AutoKey=SailId` |
| **用词** | 「业务」只指业务模块单据（`Biz*`）。`ProcessId` 称**流程设计定义键**，不称业务键 |
| **定义** | `ProcessDefId` = 定义行主键（列 `p_id`）。`ProcessId` + `Version` = 设计定义坐标 |
| **运转** | 定位一次发起 / 一岗 / 一席，只认 `ProcessInstanceId` / `ActivityInstanceId` / `TaskId` |
| **主键名** | 实体主键用完整语义名，禁止因「本表主键」简化为 `Id` |
| **排序** | 「最新 / 当前一条」按时间字段，禁止把 Guid 主键倒序当时间序 |
| **子流程** | `subId` / `SubProcessDefId` 钉被引用流程的**定义行主键**。禁止自动跟版；提示后经确认才改绑 |

```text
业务模块单据 ──挂接──► 流程设计定义 ──发起──► 流程实例 ──推进──► 活动实例 ──生成──► 待办任务
Biz*                    Process*              ProcessInstance*    ActivityInstance*       Task*
                        Activity*（图）
                        Transition*（图）
```

---

## 1. 四层

| 层 | 含义 | 典型字段 | 谁生成 |
|----|------|----------|--------|
| **A. 定义** | 流程 / 节点 / 连线在设计模型上的身份，可跨多次发起复用 | `ProcessId`+`Version`、`ActivityId`、`TransitionId`；另有 `ProcessDefId` | 设计器 / BPMN / 导入；行 PK 入库发号 |
| **B. 运转实例** | 某次发起后落库的运行行 | `ProcessInstanceId`、`ActivityInstanceId`、`TrackId`、`TaskId` | 引擎运行时发号 |
| **C. 人员 / 组织** | 谁办、属哪组 / 单位 | `UserId`、`SignId`、`GroupId`、`UnitId`、`CompanyId`、`StartUnitId` | 宿主身份 / Assignee 管道 |
| **D. 业务挂接** | 业务模块单据与流程的关联键 | `BizChannel`、`BizPK`、`BizCode`、`BizType`、`BizName` | 业务系统；引擎只原样携带 |

易混点：

| 名字 | 实际 |
|------|------|
| `ProcessId` | 流程设计定义键，与 `Version` 配对。实例上只是冗余指向定义 |
| `ProcessDefId` | 定义行主键。`GetById`、按行删除、子流程 `subId` |
| `TaskId` | 待办行主键。办理对象是 `SignId` |
| `ActivityId` | 节点设计定义 ID（BPMN 元素 id）。活动实例是 `ActivityInstanceId` |
| `BizPK` | 业务模块单据 Id。流程实例是 `ProcessInstanceId` |

---

## 2. 定义层

### 2.1 流程定义（`sf_process` / `ProcessEntity`）

| 属性 | 列 | 含义 | 解析入口 |
|------|-----|------|----------|
| `ProcessDefId` | `p_id` | 定义行主键。每次 Insert / 升版生成新行 | `ProcessManager.GetById`；按行删除；子流程 `subId` |
| `ProcessId` | `p_process_id` | 流程设计定义键，跨版本稳定 | 与 `Version` 一起：`GetByVersion`、`CreateByProcess`、发起入参 |
| `Version` | `p_version` | 定义版本 | 与 `ProcessId` 组成设计定义坐标 |
| `ProcessCode` | `p_code` | 人类可读编码，不是主键 | 列表 / Hook 匹配 |

新建时常 `ProcessDefId ≠ ProcessId`：`ProcessId` 可预置，`ProcessDefId` 由插入发号生成。`Insert` / `CreateProcess` 返回的是行 PK。

### 2.2 图元

| 属性 | 来源 | 含义 |
|------|------|------|
| `ActivityId` | BPMN `@id` | 节点设计定义 ID；实例表冗余 `activity_id` |
| `TransitionId` | SequenceFlow `@id` | 连线设计定义 ID；写入轨迹 `ti_tran_id` |
| `FromActivityId` / `ToActivityId` | 连线端点 | 定义层节点引用 |

### 2.3 引用子流程

| XML / 字段 | 层 | 运行时 |
|------------|-----|--------|
| `sf:SubInfo/@subId` → `SubProcessDefId` | 被引用流程的定义行主键 | `GetById(SubProcessDefId)` |
| `sf:SubInfo/@subProcessId` → `SubProcessId` | 被引用流程的设计定义键 | 展示 / 嵌套路径 |
| Nested 子流程 | 图内嵌套，无独立 `sf_process` 行 | `SubProcessId` 指向嵌套 process 元素 id |

设计器保存：`subId` 必须是定义行主键，禁止用 `ProcessId` 兜底。选择器无行主键则拒绝。

升版：父流程或子流程另存新版本时，不得自动改父图里的 `subId`。设计器检测钉住行落后时提示；用户确认后才改写 `subId` / `subProcessId`。

---

## 3. 运转层

| 属性 | 表 / 实体 | 含义 |
|------|-----------|------|
| `ProcessInstanceId` | `sf_proc_instance.pi_id` | 一次发起的流程实例主键 |
| `ActivityInstanceId` | `sf_act_instance.ai_id` | 某次运行到某节点的活动实例主键 |
| `TaskId` | `sf_task.tk_id` | 某办理人在该活动上的待办行主键 |
| `TrackId` | `sf_track.ti_id` | 一次办理痕迹行主键。定义侧连线仍是 `TransitionId` |
| `EntrustedTaskId` | 任务委托列 | 指向原任务行 |
| `InvokedActInstanceId` / `InvokedActivityId` | 子流程实例 | 父侧触发子流程的活动实例 / 活动定义回挂 |

实例行冗余挂着 `ProcessId` / `Version` / `ActivityId` 与 `Biz*`，便于查询和对账。定位「这一次运转」仍以实例层主键为准。实例上的定义坐标用于追溯「当时按哪套设计跑」，不是二次定位键。

---

## 4. 人员组织与业务挂接

| 属性 | 含义 |
|------|------|
| `UserId` / `UserName` | 当前操作者（命令发起人） |
| `SignId` / `SignName` | 待办办理对象。`SignKind` 空 / 0 = 人 |
| `GroupId` / `UnitId` / `CompanyId` / `StartUnitId` | 组别、办理单位、公司、发起单位 |

没有单独叫「待办人 ID」的主键列。待办行是 `TaskId`，办理对象是 `SignId`。

业务挂接现行字段是 `Biz*`。旧名 `AppName` / `AppInstanceId` / `AppInstanceCode` 已收口，对照见业务接线专题。引擎不生成业务单据主键，也不把 `BizPK` 纳入 `ISailIdSource`。

---

## 5. 命令袋与传参

| 字段 | 层 |
|------|-----|
| `BizChannel` / `BizPK` / `BizCode` / `BizType` / `BizName` | D 业务挂接 |
| `ProcessId` / `ProcessCode` / `Version` | A 流程设计定义 |
| `ProcessInstanceId` / `ActivityInstanceId` / `TaskId` | B 运转 |
| `UserId` / `UserName` / `CompanyId` / `StartUnit*` | C 人员组织 |

| 场景 | 应传 |
|------|------|
| 打开设计器 / 按定义取 XML | `ProcessId` + `Version` |
| 管理端按行删定义 | `ProcessDefId` |
| 同意 / 驳回 | `TaskId`（+ 操作者 `UserId`） |
| 强制结束某次发起 | `ProcessInstanceId` |
| 打开业务模块表单 | `BizPK`（+ `BizChannel`） |
| 子流程绑定 | `subId` = 定义行主键；`subProcessId` = 设计定义键 |
| 按定义行列任务节点 | `GetTaskActivityListByProcessDefId(processDefId)` |
| 按设计坐标列任务节点 | `GetTaskActivityList(processId, version)` |
| 按设计坐标删该版实例 | `DeleteProcessInstances(processId, version)` |

---

## 6. 排序与主键名

运转列表与「取当前一条」按时间字段：待办优先 `ActiveAt`，已办 / 完成用 `CompletedAt`，其余用 `CreatedDateTime` / `CreatedAt`。需要稳定次序时可再加语义主键作第二键。

实体主键现行名：`ProcessDefId`、`ProcessInstanceId`、`ActivityInstanceId`、`TaskId`、`TrackId`、`VariableId`、`ProcessVariableId`、`HookOutboxId`、`RuleSetId`、`LogId`、`JobInfoId`、`FormId`、`FieldActivityEditId`、`ProcessCopytoId`、`TrackAttachId`。库列保持各表自己的主键列名。

AI / KB 实体长 `Id`、宿主产品表仍用 `Id`、BPMN 图元 id，不在本契约的 rename 范围。

---

## 7. 代码锚点

| 职责 | 路径 |
|------|------|
| 定义行 / 设计键 | `ProcessEntity.ProcessDefId` / `ProcessId` |
| 命令袋 | `FlowCommandContext` |
| 子流程解析 | `SubProcessConvertor` · `DefaultProcessModelFactory` |
| 查询 API | `IWorkflowService.GetTaskActivityList*` · `DeleteProcessInstances` |
| 设计器绑定 | OA `loadSave.ts` · `SailElementConfigDialog.vue` · `subProcessVersionCheck.ts` |

---

## 修订记录

| 日期 | 说明 |
|------|------|
| 2026-12-27 | 自 2026-11-10 ID 对齐审计升格为本契约。业务挂接改按现行 `Biz*`；轨迹主键按 `TrackId`。审计正文迁入 `audit/done/` |
