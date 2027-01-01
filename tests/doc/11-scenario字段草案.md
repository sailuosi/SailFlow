# 11 · scenario.json 字段草案

> **实现真源**：代码模型与加载校验应对齐本文；变更先改本文再改代码。  
> 关联：[04-场景包规范](./04-场景包规范.md) · [07-断言与钩子探针](./07-断言与钩子探针.md)  
> 版本：草案 **0.1**（2026-12-19）

---

## 1. 根对象

| 字段 | 类型 | 必需 | 说明 |
|------|------|------|------|
| `id` | string | 是 | 稳定主键；建议与目录名一致 |
| `suite` | `"engine"` \| `"bizhooks"` \| `"oahost"` | 是 | 须与所在目录套件一致 |
| `title` | string | 是 | 短标题（可中文） |
| `description` | string | 否 | 较长说明 |
| `mapsTo` | string | 否 | 如 `专题测试 S1` |
| `tags` | string[] | 否 | 过滤用，如 `gateway`、`signforward` |
| `experimental` | bool | 否 | 默认 false；失败策略可由 CLI 分开 |
| `process` | object | 是* | 流程定义来源；*快照自带定义时可放宽，v1 仍建议必填 |
| `seed` | object | 否 | 亦可拆到 `seed.json` 再合并 |
| `seedFile` | string | 否 | 相对路径；与内联 `seed` 同时存在时：**文件覆盖同名键或深合并（实现选一种并写死）**；推荐深合并、文件优先 |
| `steps` | array | 是 | 有序步骤；可空数组仅当纯 Assert 快照场景（后置） |
| `expect` | object | 是 | **唯一终态期望** |
| `options` | object | 否 | 运行选项 |

---

## 2. `process`

| 字段 | 类型 | 必需 | 说明 |
|------|------|------|------|
| `file` | string | 条件 | 相对场景目录的定义文件 |
| `ref` | string | 条件 | 相对路径指向 `_shared` 等；与 `file` 二选一 |
| `processId` | string | 否 | 装入后使用的 Id；缺省从定义读取 |
| `version` | string | 否 | 固定版本号；缺省 `"1"` 或定义内版本 |

校验：`file` 与 `ref` 必须且只能有一个非空。

---

## 3. `seed`

| 字段 | 类型 | 说明 |
|------|------|------|
| `actors` | map\<string, Actor\> | 步骤里 `actor` 键 → 用户 |
| `org` | object | 可选假组织树摘要 |
| `variables` | map\<string, any\> | 条件袋 / 流程变量初始值 |
| `businessKey` | string | 可选业务键 |
| `bizChannel` | string | 发起写入实例的 BizChannel；空则 Host 默认 `scenario` |
| `biz` | object | 业务套件可选假数据；形式不定死 |

### 3.1 `Actor`

| 字段 | 类型 | 必需 | 说明 |
|------|------|------|------|
| `userId` | string | 是 | |
| `userName` | string | 否 | |
| `deptId` | string | 否 | |
| `roles` | string[] | 否 | |
| `groupId` | string | 否 | 写入 Performer.GroupId（组 Leave） |
| `groupRole` | string | 否 | 写入 Performer.GroupRole（如 Leader） |
| `weight` | number | 否 | 写入 Performer.Weight（票权；缺省由引擎落成 1） |

---

## 4. `steps[]`

| 字段 | 类型 | 必需 | 说明 |
|------|------|------|------|
| `id` | string | 否* | 步内 id，供 `expect.stepOutcomes` / `expect.queries` 引用；`query*` 步必填 |
| `verb` | string | 是 | 见 §4.1 |
| `actor` | string | 是* | actors 键；系统步可豁免 |
| `args` | object | 否 | 动词参数 |
| `allowFailure` | bool | 否 | 默认 false |
| `note` | string | 否 | 给人看 |

### 4.1 `verb` 建议枚举（可扩展）

| verb | 含义 | 典型 args |
|------|------|-----------|
| `start` | 发起 | `title`, `variables` |
| `startByMessage` | 消息启动 | `messageTopic`；第一岗办理人同 `start` |
| `startByTimer` | 定时启动 | 定义 `StartType` 须为 Timer（Host 先 `SetProcessTimerType`）；其余同 `start` |
| `saveVariable` | 保存流程实例变量 | `name` / `value`；条件捕获 RunAuto 前写入 Process 作用域 |
| `approve` / `run` | 同意/发送 | `nextAssignee`；并行多支用 `nextAssignees: { ActivityId\|code: actorKey }`；会签多人可用数组或 `toActors`；`toActors` 可按下一跳顺序 zip；项可为 `{ actor, assigneeRole }`（0 主办 / 1 协办 / 2 知会）；票签 `opinionAttitude` / `attitude`（Yes/No/None） |
| `reject` | 驳回 | `rejectMode`（Previous/Starter/Specified/Terminate）；Specified 另需 `rejectReturnActivityId` / `toActivity`；可选 `cancelBrothers` |
| `sendBack` | 退回 | 缺省上一节点；指定目标 `toActivity` / `targetActivityId` + `toActor`；可选 `cancelBrothers` / `isCancellingBrothersNode` |
| `resend` | 返送 | 可选 `recreateMultipleInstance` / `recreatedMultipleInstanceWhenResending` + `nextAssignees` |
| `transfer` | 转办 | `toActor` / `toActors` |
| `signForward` | 加签 | `mode`（Before/Behind/Parallel）, `toActors` |
| `consult` | 沟通 | `toActors` |
| `acknowledge` | 沟通阅办 | （参与者本人待办） |
| `recallConsult` | 收回沟通 | |
| `changeAssignee` | 改派（新全集） | `toActors`；Host 默认 `ElevateAdminOps`；可用 `adminOps` |
| `removeAssignee` | 减签 | `toActors`（待移除人） |
| `takeOn` / `claim` | 认领（Race 独占） | 无目标人 |
| `delegate` | 委派（办结回转） | `toActor` |
| `addAssignee` / `addAssist` / `addInform` | 加人 / 协办 / 知会 | `toActors` |
| `urge` | 催办（不改待办态） | 当前办理人 TaskId；Host 允许对任意打开待办代催 |
| `suspend` | 挂起 | 当前办理人 TaskId |
| `resume` | 恢复 | 按 ProcessInstanceId；可无打开待办 |
| `cancel` | 取消实例 | 按 ProcessInstanceId 或 BizPK+ProcessId |
| `withdraw` | 撤回已办 | 当前演员最近一条 Completed TaskId |
| `jump` | 跳转 | `toActivity` + `nextAssignee`；Host 默认 `ElevateAdminOps`；可选 `jumpOption` |
| `close` | 关闭（Jump End） | 当前打开待办；发起人无待办亦可 |
| `discard` | 作废实例 | 按 ProcessInstanceId |
| `terminate` | 终止实例 | 按 ProcessInstanceId 或 BizPK+ProcessId |
| `revise` | 修订（退回后重开 MI） | `nextAssignees`；会签目标用数组 |
| `reverse` | 返签已结束实例（办结/终止/取消/作废） | 最后已办人工岗办理人 |
| `runAuto` | 自动推进捕获/服务节点 | `nextAssignee` / `nextAssignees`；定时捕获须 DueAt 已到期；条件捕获须实例变量满足表达式 |
| `consumeMessage` | MQ 消费推进消息捕获 | `messageTopic`；挂起捕获上组装 `MessageRunnerView` 后 `ConsumeMessage` |
| `consumeSignal` | MQ 广播消费拉起信号开始 | `signalTopic` + 首岗 `assignee`；Host 可种子 `sf_job_detail` Subscribed |
| `copyto` | 抄送产品通道 | `toActor` / `toActors`；写入 `sf_proc_copyto` 并点火 `OnCopytoCreated`；无打开待办时仍可按实例抄送 |
| `seedSurrogate` | oahost：写入委托 | `grantor` / `agent`（actors 键或 userId）；`startAt` / `endAt`（UTC） |
| `forceDue` | oahost：拨到期 | 无；把本实例 Waiting 待办 `DueAt` 拨到过去 |
| `runHostJobs` | oahost：同步跑一轮宿主作业 | 无；`TickOnce` 消费 AutoApprove 锚点与超时策略，不启后台循环 |
| `queryReady` | 只读：个人待办分页 | `pageSize` / `pageIndex`；强制 actor→UserId + 本运转 BizPK |
| `queryCompleted` | 只读：个人已办分页 | 同 `queryReady` |
| `queryTaskView` | 只读：办理页 TaskView + `IsLastTask` | 按 BizPK+ProcessId+UserId 取我的待办，再按 TaskId 取视图 |
| `queryNextStep` | 只读：下一跳预览 | `conditions` / 扁平条件键；走 `GetNextStepInfo`；Host 合并 `seed.variables` |
| `queryPreviousStep` | 只读：退回候选 | 走 `GetPreviousStepInfo` |
| 其它 | 与引擎命令对齐时追加 | 回写本文 §4.1 |

负向步：`allowFailure: true` 时步骤失败不中断场景；用 `expect.stepOutcomes` 核对 `{ stepId, success, errorCode }`（`errorCode` 子串匹配 ExceptionType/ReasonCode/Message）。

`args` 内演员引用建议用 `toActor: "approver"` 由 Host 解析为 userId，避免步骤里写死 Id（Id 仍放 seed）。

---

## 5. `expect`

| 字段 | 类型 | 套件 | 说明 |
|------|------|------|------|
| `processInstance` | object | engine 常用 | 实例终态 |
| `openTasks` | object | engine 常用 | 打开任务 |
| `nodes` | object | 可选 | 节点实例摘要 |
| `tracks` | object | 可选 | 轨迹 |
| `hooks` | object | bizhooks 主 | 账本期望 |
| `logContains` | string[] | 可选 | 运行日志有序子串（Host 记 `step:verb`；MQ Publish 记 `mq:publish topic=…`；Consume 记 `mq:consume topic=…`） |
| `stepOutcomes` | array | 可选 | 负向步结果 |
| `queries` | array | 可选 | 只读 query 步的终态核对，见 §5.6 |
| `bizRows` | object | 后置 | 假业务表行 |
| `snapshot` | object | 可选 | 中途附着：`ref`/`file`/`processInstanceId`/`fromStep` |

### 5.1 `processInstance`

| 字段 | 类型 | 说明 |
|------|------|------|
| `status` | string | 与引擎状态语义对齐的稳定码/名 |
| `statusIn` | string[] | 多值允许 |
| `notStatus` | string | |
| `endedDateTimeEmpty` | bool | `true` 时实例 `EndedDateTime` 须为空（返签后清结束时间） |

### 5.2 `openTasks`

| 字段 | 类型 | 说明 |
|------|------|------|
| `count` | number | 打开任务数 |
| `items` | array | 可选细化：`{ actor, nodeCode?, taskType? }` |
| `containsActors` | string[] | 打开任务办理人须覆盖这些 actor 键 |

### 5.3 `tracks`

| 字段 | 类型 | 说明 |
|------|------|------|
| `match` | `"orderedSubtree"` \| `"exact"` | 默认 `orderedSubtree` |
| `verbs` | string[] | 期望动词序列（子序列或全等） |
| `actors` | string[] | 可选与 verbs 等长的 actor 键序列 |

### 5.4 `hooks`

| 字段 | 类型 | 说明 |
|------|------|------|
| `match` | `"orderedSubtree"` \| `"exact"` | 默认 `orderedSubtree` |
| `calls` | array | `{ hook, event?, payload? }` |
| `never` | string[] | hook 名黑名单 |
| `counts` | map\<string, number\> | 精确次数 |

`payload` 匹配：对期望中出现的键做子集深度比较；期望未写的键忽略。

### 5.5 `stepOutcomes`

| 字段 | 类型 | 说明 |
|------|------|------|
| `stepId` | string | 对应 step.id |
| `success` | bool | |
| `errorCode` | string | 可选，对齐引擎错误码 |

### 5.6 `queries[]`

终态比对 `Snapshot.Queries[stepId]`。`CreateSnapshot` 不得重跑中途 query。

| 字段 | 类型 | 说明 |
|------|------|------|
| `stepId` | string | 对应 query 步 `id` |
| `verb` | string | 须与该步 verb 一致 |
| `count` | number | Inbox 本实例过滤后条数 |
| `empty` | bool | `true` 表示过滤后 0 条 |
| `containsActors` / `excludesActors` | string[] | actor 键或 userId |
| `activityIds` / `activityNames` | string[] | Inbox / TaskView 节点 |
| `taskState` | string | `waiting` / `reading` / `completed` |
| `isLastTask` | bool | 仅 TaskView |
| `nextActivityIds` / `nextActivityNames` | string[] | 预览下一跳（须全部出现） |
| `excludesNextActivityIds` | string[] | 预览不得出现这些节点 |
| `nextDisabledActivityIds` | string[] | 预览中须为 Disabled 的节点 |
| `nextUserIds` | string[] | 预览节点 Users 的 userId（须全部出现） |
| `previousActivityIds` | string[] | 退回候选（须全部出现） |
| `hasGatewayPassed` | bool | 仅 PreviousStep |

---

## 6. `options`

| 字段 | 类型 | 默认 | 说明 |
|------|------|------|------|
| `keepOnFailure` | bool | false | 失败是否等同 `--keep`（跳过按流程实例 id 删除） |
| `timeoutMs` | number | 实现默认 | 整场景超时 |
| `requires` | string[] | `[]` | 如 `["sqlserver"]`；当前环境不满足则 skip |
| `suppressNotifier` | bool | false | bizhooks：探针 Notifier 不记账；业务 Status/Finish 等 Hook 仍记账 |

---

## 7. 完整示例 · engine

```json
{
  "id": "S01-linear-approve",
  "suite": "engine",
  "title": "直线任务同意办结",
  "mapsTo": "专题测试 S1",
  "tags": ["linear", "approve"],
  "process": { "file": "process.bpmn.xml", "version": "1" },
  "seed": {
    "actors": {
      "applicant": { "userId": "u-app", "userName": "甲" },
      "approver": { "userId": "u-apr", "userName": "乙" }
    },
    "variables": {}
  },
  "steps": [
    { "id": "s1", "verb": "start", "actor": "applicant", "args": { "title": "场景S01" } },
    { "id": "s2", "verb": "approve", "actor": "approver" }
  ],
  "expect": {
    "processInstance": { "status": "completed" },
    "openTasks": { "count": 0 },
    "tracks": {
      "match": "orderedSubtree",
      "verbs": ["start", "approve"]
    }
  },
  "options": { "keepOnFailure": true }
}
```

---

## 8. 完整示例 · bizhooks

```json
{
  "id": "H01-start-finish-status",
  "suite": "bizhooks",
  "title": "发起至办结的状态回写钩子",
  "tags": ["hooks", "status", "finish"],
  "process": { "ref": "../_shared/processes/linear.bpmn.xml" },
  "seed": {
    "actors": {
      "applicant": { "userId": "u-app" },
      "approver": { "userId": "u-apr" }
    },
    "businessKey": "H01-001"
  },
  "steps": [
    { "verb": "start", "actor": "applicant" },
    { "verb": "approve", "actor": "approver" }
  ],
  "expect": {
    "processInstance": { "status": "completed" },
    "hooks": {
      "match": "orderedSubtree",
      "calls": [
        { "hook": "ProcessStatus", "payload": { "status": "completed" } },
        { "hook": "OnFinish" }
      ],
      "counts": { "OnFinish": 1 }
    }
  }
}
```

---

## 9. 校验清单（加载期）

- [ ] `id`/`suite`/`title`/`process`/`steps`/`expect` 存在  
- [ ] `suite` 与目录一致  
- [ ] `process.file` 或 `ref` 文件存在  
- [ ] 每个 step 的 `actor` 能在 `seed.actors` 解析（豁免规则除外）  
- [ ] `query*` 步必须有 `id` 与 `actor`  
- [ ] `expect` 至少包含对应该 suite 的有意义块（engine / oahost 建议有实例或任务；bizhooks 建议有 `hooks`）  
- [ ] 未知顶层字段：v1 **警告不失败**（便于向前兼容）

---

## 10. 修订记录

| 版本 | 日期 | 说明 |
|------|------|------|
| 0.1 | 2026-12-19 | 首版草案，随讨论落文档 |
| 0.1.1 | 2026-12-19 | 对齐 D11：共用库 + 按流程实例 id 清理（`keepOnFailure` 语义） |
| 0.2 | 2026-12-19 | 落地 `expect.tracks`；动词含 reject/sendBack/resend；approve 支持 nextAssignee |
| 0.3 | 2026-12-19 | 只读 `query*` 步与 `expect.queries` |
