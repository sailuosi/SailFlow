# 专题 · biz 参数

> 状态：**现行契约**（2027-01-01）  
> 用途：把流程里给业务用的参数按**界面落点、存储位置、引擎态度、匹配用途**写清。覆盖实例 `biz*`、定义级 `AppType` / `GroupCode`、节点 `bizStage` / `bizState` / `bizCode`，以及同屏出现、容易混用的配套键。  
> 读者：流程管理员、设计器使用者、业务宿主开发者。  
> 关联：[特性说明-业务接线.md](../特性说明-业务接线.md) · [theme/专题-流程实例标题与业务字段.md](../theme/专题-流程实例标题与业务字段.md) · [theme/专题-流程ID语义.md](../theme/专题-流程ID语义.md) · [专题-业务回写.md](./专题-业务回写.md) · [OA/专题-审批业务门面.md](../OA/专题-审批业务门面.md)

---

## 0. 参数目录

引擎负责**落库、透传、按名单匹配**；业务字典含义由宿主解释。流转图按 BPMN 与办理命令走；业务表 Status 由宿主在门面或 Sync Hook 里改。

下面按层分组。每个参数单独写清：**功能界面、用途设定、存储、引擎态度**。写入路径与匹配细表见后文各节。

匹配时空名单表示不限。名单非空时，对应值必须非空且命中，比较忽略大小写。

### 0.1 实例挂接 · `biz*` 与标题

发起时由宿主或 FormBiz 组袋写入；办理页、列表、运维详情读取展示。用户侧一般不手填整组 `biz*`。

#### `BizChannel` · 通道

| 项 | 说明 |
|----|------|
| **功能界面** | 发起：FormBiz / 业务发起 API 写入。实例运维详情标签 **通道**。办理页用通道回填业务表单。HTTP 入参 `FormCode` 写入后与本字段同值。 |
| **用途设定** | 标明这次审批属于哪一类业务接入，例如 `leave`、`ZhxtDangRisk`。审批门面按它取 Handler；Gate / Hook / Notifier / NextStep 的 `BizChannels` 按它过滤。一通道登记一个 Handler。 |
| **存储** | 实例列 `pi_biz_channel`。活动、任务、转移、待办视图常冗余。 |
| **引擎态度** | 透传；按名单匹配；不解释通道字典。通道为空时，门面 Lifecycle 跳过，Completing 放行。 |
| **旧名** | `AppName` |

#### `BizPK` · 业务单号

| 项 | 说明 |
|----|------|
| **功能界面** | 发起：`OnSubmit` 插业务行后写出。实例运维详情标签 **业务单号**。列表卡片在单据编码为空时用主键占位。办理页用它打开业务表单。 |
| **用途设定** | 业务单据主键。终态回写、进度查询 `QueryProgressByBizPKs`、表单回填都靠它对上那张单。门面终态要求通道和主键都非空。 |
| **存储** | 实例列 `pi_biz_pk`。活动、任务、待办视图常冗余。 |
| **引擎态度** | 透传；查询和对账的关联键。定位「这一次运转」仍用 `ProcessInstanceId` / `TaskId`。 |
| **旧名** | `AppInstanceId` |

#### `BizType` · 业务类型

| 项 | 说明 |
|----|------|
| **功能界面** | 发起袋可选写入。实例运维详情标签 **业务类型**。分类目录与大厅归堆看流程分类 `AppType`。 |
| **用途设定** | 业务种类码，例如 `leave`、`erp_po`。给 Hook / NextStep 的 `BizTypes`、以及业务列表再收窄。取值由宿主字典约定。 |
| **存储** | 实例列 `pi_biz_type`。 |
| **引擎态度** | 透传；按名单匹配；不解释种类字典。可空。 |

#### 实例 `BizCode` · 业务编码

| 项 | 说明 |
|----|------|
| **功能界面** | 发起袋可选写入；创建 Hook 可补。实例运维详情标签 **业务编码**。待办 / 我的流程 / 实例卡片优先展示此编号。标题规则可引用 `BizCode`。 |
| **用途设定** | 单据编号，给人看、给检索用，例如 `QJ-2027-001`。与节点属性「业务编码」`sf:bizCode` 分属两层。 |
| **存储** | 实例列 `pi_biz_code`。活动实例 `ai_biz_code` 冗余的也是这张单据的编码。 |
| **引擎态度** | 不解释字典；不参与门面主路由。 |
| **旧名** | `AppInstanceCode` |

#### `BizName` · 业务名称

| 项 | 说明 |
|----|------|
| **功能界面** | 发起袋可选写入。实例运维详情标签 **业务名称**。待办列、标题回落可读此值。 |
| **用途设定** | 业务单据的显示名，可与通道、编码不同。宿主按业务表字段填。 |
| **存储** | 实例列 `pi_biz_name`。 |
| **引擎态度** | 不解释；可空。 |

#### `Title` · 标题

| 项 | 说明 |
|----|------|
| **功能界面** | 办理页大标题。实例运维详情标签 **标题**。待办、我的流程、门户列表优先读此列。设计器流程设置可配标题规则，启动时由入参 / 创建 Hook / 标题规则写入。 |
| **用途设定** | 这一次审批对外展示的标题。空时回落 `ProcessName`（定义名快照）。改标题不改流程定义名。 |
| **存储** | 实例列 `pi_title`。 |
| **引擎态度** | 展示优先读此列；不把 `ProcessName` 当标题正本。 |

### 0.2 定义分类与发布

落在流程定义行或宿主发布元数据上，管理员在「流程定义 · 基本信息」和「流程分类」里设定。

#### `AppType` · 流程分类

| 项 | 说明 |
|----|------|
| **功能界面** | **管理 · 流程分类**：编码、名称、归属、流程数。页头说明：分类目录存 `sf_process_category`；绑定写入流程定义 `AppType`。**流程定义 · 基本信息** 标签 **流程分类**，可搜索下拉，选项为目录 `Code` / `Name`，占位「请选择流程分类」；OA 标为必填。发起大厅左栏「流程分类」、流程定义列表分类树、模板廊筛选、待办 / 已办 / 我的流程树按此归堆。未选分类的定义进入 **未分类**。 |
| **用途设定** | 大厅和目录把流程归到哪一栏。分类编码来自目录 `Code`，保存进定义行。也可作为 Hook / NextStep / 审批门面的 `AppTypes` 范围。`GetSingleByAppType` 要求该分类下恰好一条定义。 |
| **存储** | `sf_process.p_app_type`，最长 64。分类码落在定义行。Match 前填入上下文 `AppType`。 |
| **引擎态度** | 按类型检索定义；按名单匹配。BPMN 节点类型、实例 `BizType` 各用自己的字段。 |

#### `BusinessType` · 业务标识

| 项 | 说明 |
|----|------|
| **功能界面** | **流程定义 · 基本信息** 标签 **业务标识**，占位「如 leave，同层唯一、不加流水」。发起页折叠「按业务标识 / 单位解析流程」里同样有 **业务标识**，填后可「解析生效流程」。 |
| **用途设定** | 宿主按单位解析「当前生效的是哪条已发布定义」。取值常与业务通道对齐，所属轴是发布路由。大厅分类仍走 `AppType`。 |
| **存储** | 宿主流程元数据，随发布/解析使用。 |
| **引擎态度** | 引擎主 Match 读实例 `BizChannel` 与定义 `AppType` / `GroupCode`。业务标识由宿主解析入口消费。 |

#### `ProcessCode` · 流程标识

| 项 | 说明 |
|----|------|
| **功能界面** | **流程定义 · 基本信息** 标签 **流程标识**，占位「请输入流程标识，以字母或下划线开头」。新建后不可改。zhxtapi 设计器流程设置另有 **流程编码**，占位 `sf:code，可选`，写在 BPMN 流程根。 |
| **用途设定** | 定义行对外契约码。Gate / Hook / Notifier 的 `ProcessCodes` 按它匹配。BPMN 流程根 `sf:code` 是设计身份码，和「流程标识」分栏保存。 |
| **存储** | 定义表 `sf_process.p_code`。BPMN `sf:code` 另存在 XML。 |
| **引擎态度** | Match 前 Ensure 填入上下文 `ProcessCode`；不解释编码含义。 |

### 0.3 定义分组

#### `GroupCode` · 分组编码

| 项 | 说明 |
|----|------|
| **功能界面** | **zhxtapi 设计器**：点画布空白 → 流程设置 → 基本属性 → **分组编码**，占位「`sf:groupCode`，多流程共用；Hook/NextStep Match 用」。bpmn-js 属性面板 Sailflow 组有 **分组 (sf:groupCode)**。**OA 样例设计器** 流程设置基本属性目前为名称 / Id / 可执行 / 文档说明；分组写在流程根 `sf:groupCode` 后引擎即可解析。节点属性面板不编分组。 |
| **用途设定** | 多条流程共用一族业务能力。风险等多定义场景写同一 `groupCode`，Handler / Prepare 按族登记一次。Hook / NextStep / 审批门面的 `GroupCodes` 按它过滤。 |
| **存储** | BPMN `<bpmn:process sf:groupCode="...">`；内存 `Process.GroupCode`。实例表、任务表不落此值。Match 时从定义 XML / XPDL / facet 缓存解析。 |
| **引擎态度** | 不解释族码；按名单匹配。定义未写分组时上下文为空串。 |

同屏容易撞名、但用途不同的字段：

#### 任务 `GroupId` · 组别

| 项 | 说明 |
|----|------|
| **功能界面** | 待办、已办、实例运维上的组别列；来自办理人 `Performer` 快照。设计器流程设置里没有这一栏。 |
| **用途设定** | 办理人所属组，给列表筛选、门户推送、报表归集。流程族匹配用 `GroupCode`。 |
| **存储** | 任务列 `tk_group_id`；活动实例常同步。 |
| **引擎态度** | 原样落库；不按组别改流转。 |

#### 任务 `UnitId` · 办理单位

| 项 | 说明 |
|----|------|
| **功能界面** | 待办 / 活动上的办理单位列；发起解析流程时另有 **办理单位** 输入框（Resolve 用）。 |
| **用途设定** | 办理人单位快照，给列表和权限过滤。发起单位快照是 `StartUnit*`。 |
| **存储** | 任务列 `tk_unit_id`（及编码、名称）；活动实例常同步。发起单位在 `pi_start_unit_*`。 |
| **引擎态度** | 原样落库；不按单位改流转。 |

### 0.4 节点业务面

设计器打开活动节点 → **基本信息**。OA 样例面板已露出下列各栏；zhxtapi 节点面板当前露出编码、URL、文档说明，阶段 / 状态值 / 业务编码以 BPMN `sf:biz*` 为准，引擎按 XML 解析。

#### 节点 `sf:code` · 编码

| 项 | 说明 |
|----|------|
| **功能界面** | 节点属性 · 基本信息，标签 **编码**，占位 `sf:code`。与 URL 同一行。 |
| **用途设定** | 这一岗的稳定编码。Hook / Gate / Notifier 的 `ActivityCodes` 按它匹配。场景例：H33 用 `sf:code=H33_PREPARE` 限定 Prepare。 |
| **存储** | BPMN 节点 `sf:code`；内存 `Activity.ActivityCode`。Hook 上下文 `ActivityCode`。 |
| **引擎态度** | 定义标识；可匹配。常规 Hook 组装时按当前活动填写。 |

#### 节点 `sf:url` · URL

| 项 | 说明 |
|----|------|
| **功能界面** | 节点属性 · 基本信息，标签 **URL**，占位 `sf:url`。 |
| **用途设定** | 宿主办理页 / 表单地址提示。某一岗要打开专用办理页时配在这里。整单默认页还可看定义行 `PageUrl`。 |
| **存储** | BPMN 节点 `sf:url`；内存 `Activity.ActivityUrl`。下一跳 `NodeView` 可带出。 |
| **引擎态度** | 透传地址；宿主决定是否打开。 |

#### 节点 `sf:bizStage` · 阶段

| 项 | 说明 |
|----|------|
| **功能界面** | OA 节点属性 · 基本信息，标签 **阶段**，占位 `sf:bizStage`。感叹号原文：节点业务阶段标识（`sf:bizStage`）。引擎不解释；宿主 Hook / 业务可按阶段分支，类似实例 BizPK 的业务自用字段。 |
| **用途设定** | 标明这一岗在业务上处于哪一阶段，例如 `dept_review`。宿主按阶段分支回写或展示。 |
| **存储** | BPMN `sf:bizStage`；内存 `Activity.BizStage`。Hook 上下文 `ActivityBizStage`。活动实例表不强制落此列。 |
| **引擎态度** | 不解释字典。Executing / Executed 填写 `ActivityBizStage`。 |

#### 节点 `sf:bizState` · 状态值

| 项 | 说明 |
|----|------|
| **功能界面** | OA 节点属性 · 基本信息，标签 **状态值**，整数输入，可清空，占位 `sf:bizState`。感叹号原文：节点业务状态码（整型，`sf:bizState`）。引擎不解释；宿主自读，常用于业务字典映射。 |
| **用途设定** | 设计期给这一岗约定的业务状态码。宿主读取后可写入业务表；业务表 Status 由门面或 Sync Hook 按宿主逻辑更新。 |
| **存储** | BPMN `sf:bizState`（字符串整数）；内存 `Activity.BizState`（int）。Hook 上下文 `ActivityBizState`。属性缺失或无法解析时为 `0`。 |
| **引擎态度** | 不解释字典。Executing / Executed 填写 `ActivityBizState`。设计器空表示未设。 |

#### 节点 `sf:bizCode` · 业务编码

| 项 | 说明 |
|----|------|
| **功能界面** | OA 节点属性 · 基本信息，标签 **业务编码**，占位 `sf:bizCode`。感叹号原文：节点业务编码（`sf:bizCode`）。引擎不解释；与流程实例上的 BizCode（单据编码）不同命名空间。实例运维里的 **业务编码** 读的是实例列。 |
| **用途设定** | 这一岗在业务侧的编码，供宿主按岗分支。单据编号走实例 `BizCode`。 |
| **存储** | BPMN `sf:bizCode`；内存 `Activity.BizCode`。Hook 上下文 `ActivityBizCode`。 |
| **引擎态度** | 不解释字典。Executing / Executed 填写 `ActivityBizCode`。 |

---

## 1. 先分清四条轴

同一句话里出现「业务类型 / 分类 / 分组 / FormCode」时，按下表对号：

| 口语 | 正典名 | 典型值 | 所属轴 |
|------|--------|--------|--------|
| 这是哪一类业务接入 | `BizChannel` | `leave`、`ZhxtDangRisk` | 实例挂接 / 门面路由 |
| 这张单据的主键 | `BizPK` | 请假单 Id | 实例挂接；定位这一次运转仍用 `ProcessInstanceId` |
| 单据种类（可选） | `BizType` | `leave`、`erp_po` | 实例挂接 |
| 单据编号（展示/检索） | 实例 `BizCode` | `QJ-2027-001` | 实例挂接；节点业务编码见 `sf:bizCode` |
| 大厅里归哪一栏 | `AppType` | 分类目录 `Code` | 定义分类 |
| 多条流程共用一族能力 | `GroupCode` | `dangRisk`、`approval-facade` | 定义分组；任务组别见 `GroupId` |
| 这一岗在业务上处于哪阶段 | 节点 `bizStage` | `dept_review` | 节点业务面 |
| 按单位解析用哪条已发布定义 | OA `BusinessType` | `leave` | 宿主发布路由 |

匹配时空名单表示不限。名单非空时，对应值必须非空且命中，比较忽略大小写。

---

## 2. 实例 `biz*` 系列

各参数的功能界面与用途设定见 §0.1。本节补写入路径与匹配。

### 2.1 字段定义

启动袋：`BizDataDto`。链式入口：`RunBuilder.UseBiz(...)`。FormBiz：`OnSubmit` 写出后 `ToRunner()`。

| 参数 | 列 | 谁写 | 引擎态度 | 功能用途 |
|------|-----|------|----------|----------|
| `BizChannel` | `pi_biz_channel` | 发起 / FormBiz | 透传；`BizChannels` 可匹配；审批门面按它取 Handler | 业务通道。HTTP `FormCode` 是别名，写入后与 `BizChannel` 同值 |
| `BizPK` | `pi_biz_pk` | `OnSubmit` 或调用方 | 透传；进度查询、待办定位常用关联键 | 业务单据主键。门面终态回写要求通道和主键都非空 |
| `BizType` | `pi_biz_type` | 发起可选 | 透传；`BizTypes` 可匹配 | 业务种类码，给 Hook / 列表再收窄 |
| `BizCode` | `pi_biz_code` | 发起可选；创建 Hook 可补 | 不解释字典 | 单据编号，列表检索、办理页展示 |
| `BizName` | `pi_biz_name` | 发起可选 | 不解释 | 业务名称，待办列、标题回落 |
| `Title` | `pi_title` | 启动入参 / 创建 Hook / 标题规则 | 展示优先读此列 | 实例对外标题 |

`UseBiz` 参数顺序：

```csharp
.UseBiz(bizPK, bizChannel, bizCode: null, bizType: null, bizName: null)
```

第二参是通道，第三参才是单据编码。通道写入 `bizChannel`，单据编号写入 `bizCode`。

活动实例、任务、转移、待办视图会冗余 `BizChannel` / `BizPK`（活动上还有实例 `BizCode`），方便列表和对账。定位「这一次运转」仍认 `ProcessInstanceId` / `TaskId`。

### 2.2 界面

发起侧通常不让用户手填整组 `biz*`。宿主按表单或业务服务组袋：

| 界面 | 用户看见的 | 背后写入 |
|------|------------|----------|
| FormBiz 发起 | 业务表单 | `OnSubmit` 插业务行，写出 `BizPK`；`BizChannel` = Handler 通道 |
| 请假等产品发起页 | 表单字段 | 宿主 API 组 `BizData` 后 `Start` |
| 办理页标题 | `Title`，空则流程名 | 读实例，不改 `biz*` |
| 待办 / 我的流程 / 实例管理卡片 | 业务编码或主键 | 展示 `BizCode`，空则 `BizPK` |
| 实例运维详情 | **标题** / **业务单号** / **业务编码** / **业务名称** / **通道** | 分别读 `Title` / `BizPK` / `BizCode` / `BizName` / `BizChannel` |
| 办理页表单区 | 业务表单 | 用 `BizPK` + `BizChannel` 回填 |

办理页深链仍可能带旧名 `AppInstanceId` / `AppName`，读侧兼容；新写入一律用 `BizPK` / `BizChannel`。

### 2.3 写入与沿用

```text
OnSubmit 写出 BizPK / 可选 BizType·BizCode·BizName
  → Start：BizChannel + BizPK 落入实例
  → 后续办理命令从实例/待办视图带出
  → 终态 Hook 用实例通道取 Handler，用 BizPK 改业务表
```

通道或主键为空：审批门面 Lifecycle 静默跳过，Completing 放行。业务若要求必填，在 `OnSubmit` 或 Completing 里自行拒绝。

创建 Hook（`IProcessInstanceCreateHook`）可在 Insert 之后改 `Title` / `Biz*`，须用同事务 `Kit`。它匹配 `BizChannels` / `BizTypes` / `GroupCodes` / `AppTypes`，不改流转。

### 2.4 运行匹配

| 消费方 | 读哪个 | 空名单 | 未命中 |
|--------|--------|--------|--------|
| 审批门面 Registry | 实例 `BizChannel` | — | 无 Handler → 不回写；Completing 放行 |
| Gate / Hook / Notifier / CreateHook | `BizChannels`、`BizTypes` | 不限 | 该条能力不执行 |
| NextStep Prepare / Filter | `BizChannels`、`BizTypes` | 不限 | 该条 Prepare 不写袋 |
| `QueryProgressByBizPKs` | `BizChannel` + `BizPK[]`（≤1000） | 通道必填 | 无行则空列表；权限归宿主 |

旧名对照：`AppName` → `BizChannel`，`AppInstanceId` → `BizPK`，`AppInstanceCode` → `BizCode`。`FormCode` 在 Handler 上已废弃，HTTP 仍可把 FormCode 当作通道别名。

---

## 3. `AppType` · 流程分类

功能界面与用途设定见 §0.2。本节补分类目录、大厅消费与匹配。

### 3.1 定义

| 项 | 口径 |
|----|------|
| 存储 | `ProcessEntity.AppType`，列 `p_app_type`，最长 64 |
| 含义 | 定义行上的应用/业务分类标签；BPMN 节点类型与实例 `BizType` 各走自己的字段 |
| 引擎 | 按类型检索定义；Match 前填入上下文 `AppType`；分类码落在定义行 |
| 产品含义 | 流程分类目录里的 **分类编码**（`sf_process_category.Code`） |

`GetSingleByAppType` 要求该分类下**恰好一条**定义，否则抛错。目录浏览、发起大厅用列表过滤，不走这条「必须唯一」查询。

### 3.2 界面

**分类目录**（管理 · 流程分类）

| 控件 | 含义 |
|------|------|
| 编码 | 写入流程 `AppType` 的稳定码；新建后不可改 |
| 名称 | 大厅、列表、树节点上给人看的名字 |
| 归属 | 公共 / 单位；删除为逻辑删除 |
| 流程数 | 当前 `AppType` 等于该编码的定义条数 |

页头说明：分类目录存 `sf_process_category`；绑定写入流程定义 `AppType`。

**流程定义 · 基本信息**

| 标签 | 控件 | 保存 |
|------|------|------|
| 流程分类 | 可搜索下拉，选项来自分类目录 `Code` / `Name` | `AppType = category` |
| 业务标识 | 文本，如 `leave` | 写入宿主 `BusinessType`，供按单位解析生效定义 |

OA 基本信息把「流程分类」标为必填。未选分类的定义在大厅、列表、模板廊进入 **未分类**。

**消费这些分类的界面**

| 界面 | 行为 |
|------|------|
| 发起大厅 | 左栏按分类列流程；卡片显示分类名 |
| 流程定义列表 | 左栏分类树；详情「分类」列把 `AppType` 译成目录名称 |
| 模板廊 | 按分类筛选模板 |
| 待办 / 已办 / 我的流程树 | 按流程分类归堆，便于找单 |

改分类只影响**之后**的目录展示和 Match。已跑实例的上下文在 Match 前按当前定义行解析 `AppType`；升版后以新版本定义行为准。

### 3.3 匹配

上下文 `AppType` 来自定义行，Match 前 Ensure。定义未填分类时，上下文得到空串。

| 消费方 | 选项 | 定义无 `AppType` |
|--------|------|------------------|
| Gate / Hook / Notifier / CreateHook | `AppTypes` | 名单非空 → 不命中 |
| NextStep | `AppTypes` / `ForAppType` | 同上 |
| 审批门面 Handler | `ISailApprovalBusiness.AppTypes` | 名单非空 → Lifecycle 跳过，Completing 放行；Prepare 继承该名单 |

只配 `AppTypes`、不配 `ProcessCodes` / `ProcessIds` 时，流程维视为放行，再与分类名单 AND。

---

## 4. `GroupCode` · 流程分组

功能界面与用途设定见 §0.3。本节补解析、宿主露出与匹配。

### 4.1 定义

| 项 | 口径 |
|----|------|
| 存储 | BPMN `<bpmn:process sf:groupCode="...">`；内存 `Process.GroupCode` |
| 不落 | 实例表、任务表。Match 时从定义 XML / XPDL 缓存解析 |
| 引擎 | 不解释族码含义；按名单匹配 |
| 产品含义 | 多条流程共用一族业务能力。风险首报等多定义场景用同一 `groupCode`，Handler / Prepare 只登记一次 |

解析顺序：先看 `SailClient.Cache` 里的 XPDL；没有则 `CreateByProcess` 读 XML。facet 缓存 TTL 为 3600 秒。`ProcessModelFactory.ClearCache` / `Invalidate` 会连同失效 facet 键。保存定义后走清缓存，Match 才能立刻看到新分组。

### 4.2 界面

引擎只认流程根属性。保存进 BPMN 后，无论从哪一栏写入，Match 都读 `sf:groupCode`。

| 入口 | 标签 | 当前露出 |
|------|------|----------|
| zhxtapi 设计器 · 点画布空白 · 流程设置 · 基本属性 | **分组编码** | 有。占位：`sf:groupCode`，多流程共用；Hook / NextStep Match 用。同卡还有 **流程编码**（`sf:code`，可选） |
| zhxtapi bpmn-js 属性面板 · Sailflow | **分组 (sf:groupCode)** | 与「编码 (sf:code)」「URL (sf:url)」同组。引擎 Match 读流程根上的值 |
| OA 样例设计器 · 流程设置 · 基本属性 | 名称 / Id / 可执行 / 文档说明 | 当前未露出分组编码。分组写在流程根 `sf:groupCode` 即可被引擎解析 |
| 直接改 BPMN | `<bpmn:process sf:groupCode="...">` | 保存定义并清缓存后生效 |

OA 流程定义编辑页的 **流程标识** 写入 `sf_process.p_code`（`ProcessCode`），服务 Hook `ProcessCodes`。设计器流程根上的 `sf:code` 是 BPMN 身份码，和分类 `AppType`、分组 `GroupCode` 分栏保存。

节点属性面板编辑的是节点身份和节点业务栏，分组只挂在流程根。

任务组别与配置项分组：

| 名字 | 所在 | 含义 |
|------|------|------|
| 任务 `GroupId` / `GroupName` / `GroupRole` | 待办 / 活动实例 | 办理人所属组快照，给列表筛选 |
| 系统配置 `groupCode` | 宿主配置页 | 配置项分组，不进流程 Match |

### 4.3 匹配

上下文 `GroupCode` 在 Match 前 Ensure；定义未写分组时为空串。

| 消费方 | 选项 | 定义无分组 |
|--------|------|------------|
| Gate / Hook / Notifier / CreateHook | `GroupCodes` | 名单非空 → 不命中 |
| NextStep | `GroupCodes` / `ForGroupCode` | 同上 |
| 审批门面 Handler | `GroupCodes` | 名单非空 → 终态不回写，Completing 放行；`OnNextStepPrepare` 继承该名单 |

例：风险通道 Handler 声明 `GroupCodes = ["dangRisk"]`。只有流程根 `sf:groupCode=dangRisk` 的定义会走该 Handler 的 Completing、终态和条件袋。同通道但未写分组的定义，门面当范围未命中处理。

---

## 5. 节点上给业务用的属性

各栏的功能界面与用途设定见 §0.4。设计器打开人工节点等活动，**基本信息**里与业务接线相关的栏如下。引擎解析进 `Activity`，不把字典含义写进流转。

### 5.1 界面（节点属性 · 基本信息）

| 标签 | 控件 | BPMN | 占位 / 提示 |
|------|------|------|-------------|
| 节点名称 | 必填文本 | `@name` | 办理页岗名 |
| 节点 Id | 只读 | `@id` | 设计键 `ActivityId` |
| **编码** | 文本 | `sf:code` | 节点编码；Hook `ActivityCodes` 可匹配 |
| **URL** | 文本 | `sf:url` | 宿主办理页 / 表单地址提示；引擎不打开 |
| 文档说明 | 多行文本 | `documentation` | 给人看的说明 |
| **阶段** | 文本 + 感叹号说明 | `sf:bizStage` | 节点业务阶段标识。引擎不解释；宿主 Hook / 业务可按阶段分支 |
| **状态值** | 整数，可清空 | `sf:bizState` | 节点业务状态码。引擎不解释；宿主自读，常映射业务字典 |
| **业务编码** | 文本 + 感叹号说明 | `sf:bizCode` | 节点业务编码。实例单据 `BizCode` 走实例列 |

阶段 / 状态值 / 业务编码是纯业务接线。编码、URL 同属节点身份与宿主打开页，常一起配。

当前界面：

| 宿主 | 节点 · 基本信息已露出 |
|------|------------------------|
| OA 样例设计器 | 编码、URL、文档说明、**阶段**、**状态值**、**业务编码**。阶段/业务编码旁有感叹号说明；状态值旁说明为「节点业务状态码（整型，sf:bizState）。引擎不解释；宿主自读，常用于业务字典映射。」 |
| zhxtapi 设计器 | 编码、URL、文档说明。阶段 / 状态值 / 业务编码以 BPMN `sf:biz*` 为准；引擎按 XML 解析 |

感叹号原文（OA）：

- 阶段：节点业务阶段标识（`sf:bizStage`）。引擎不解释；宿主 Hook / 业务可按阶段分支，类似实例 BizPK 的业务自用字段。
- 业务编码：节点业务编码（`sf:bizCode`）。引擎不解释；与流程实例上的 BizCode（单据编码）不同命名空间。

保存规则：

- 文本去空白；空则不写属性。
- `bizState` 空表示未设；能解析的整数截断后写入。无法解析的内容设计器不落有效整数。
- 运行时 `Activity.BizState` 在属性缺失或无法解析时为 `0`。业务若把 `0` 当合法状态，需自己约定「未设」与 `0` 的差别；Hook 未填 `ActivityBizState` 时也是 `0`。

### 5.2 字段对照

| UI | BPMN | `Activity` | Hook 上下文 | 引擎态度 |
|----|------|------------|-------------|----------|
| 编码 | `sf:code` | `ActivityCode` | `ActivityCode` | 定义标识；可匹配 |
| URL | `sf:url` | `ActivityUrl` | 一般不进 Hook 袋；下一跳 `NodeView` 可带出 | 宿主打开页 |
| 阶段 | `sf:bizStage` | `BizStage` | `ActivityBizStage` | 不解释 |
| 状态值 | `sf:bizState` | `BizState`（int） | `ActivityBizState` | 不解释 |
| 业务编码 | `sf:bizCode` | `BizCode` | `ActivityBizCode` | 不解释 |

活动实例表不强制落这三列业务属性。运行时从当前定义解析即可。活动实例上的 `ai_biz_code` 冗余的是**实例单据编码**；节点业务编码读 `Activity.BizCode` / Hook `ActivityBizCode`。

流程定义行另有 `PageUrl`（`p_page_url`），是整单默认办理页；节点 `sf:url` 可覆盖到具体岗。两者都由宿主决定是否打开。

### 5.3 透传时机

`ActivityBizStage` / `ActivityBizState` / `ActivityBizCode` 在节点 **Executing / Executed** 路径填写。活动 Created / Ready / Completed、命令 Hook、Notifier 这三项保持缺省。读节点业务态时认准事件种类：`ActivityBizState` 为 `0` 或阶段/编码为空时，先核对事件是否已填写这三项。

`ActivityCode` 在常规 Hook 组装时按当前活动填写，可供 `ActivityCodes` 匹配。

### 5.4 业务怎么用

| 需求 | 配哪里 | 运行时读哪里 |
|------|--------|--------------|
| 部门审和领导审走不同回写 | 两岗不同 `bizStage` 或 `bizCode` | Executing Hook 的 `ActivityBiz*` |
| 把业务表 Status 写成设计期状态码 | 岗上 `bizState` | 同上，宿主自己写表 |
| 按岗过滤 Hook | 岗上 `sf:code` | 注册 `ActivityCodes` |
| 某岗打开专用办理页 | 岗上 `sf:url` | 宿主办理壳，不经引擎跳转 |

`sf:bizState` 进入节点定义和 Hook 上下文。终态回写走审批门面或 Sync Hook。

---

## 6. 审批门面与 NextStep 怎么吃这些参数

Handler 主路由键是 `BizChannel`。可选范围：

| Handler 属性 | 对照运行值 | 空 | 非空未命中 |
|--------------|------------|----|------------|
| `GroupCodes` | 定义 `sf:groupCode` | 不限 | Lifecycle 跳过；Completing 放行；Prepare 不写袋 |
| `AppTypes` | 定义 `AppType` | 不限 | 同上 |
| `ProcessIds` | 定义 `ProcessId` | 不限 | 同上 |

`UseApprovalBusiness` 对每个 Handler 调用 `OnNextStepPrepare`。Prepare 未自写范围时，填入该 Handler 的通道以及非空的 `GroupCodes` / `AppTypes` / `ProcessIds`。

整门面还可以用 `ApprovalBusinessOptions` 再套一层 `ProcessCodes` / `ProcessIds` 白名单。那是引擎 Hook/Gate 的流程维，和 Handler 自己的范围是 AND 关系。

---

## 7. 配置检查单

- [ ] 发起写出稳定的 `BizChannel`，且与 Handler / HTTP FormCode 一致（忽略大小写）。
- [ ] `OnSubmit` 写出非空 `BizPK`，终态才能回写到正确单据。
- [ ] 实例 `BizCode` 只表示单据编号；节点业务编码走 `sf:bizCode`。
- [ ] 大厅分类选目录编码，保存进 `AppType`。业务接入通道写 `BizChannel`。产品若对齐两者，在宿主文档里写明。
- [ ] 多流程共用一族能力时，各定义写同一 `sf:groupCode`，Handler 声明同一 `GroupCodes`。
- [ ] 任务组别用 `GroupId`；流程族用 `GroupCode`。
- [ ] OA 设计器改分组时，确认流程根 XML 已写入 `sf:groupCode`；zhxtapi 可在流程设置「分组编码」保存。
- [ ] 节点阶段 / 状态 / 业务编码只给宿主读；回写业务表走门面或 Sync Hook，并用 `ctx.Kit`。
- [ ] 读 `ActivityBiz*` 时确认事件是 Executing / Executed。
- [ ] 改了定义上的 `AppType` 或 BPMN `groupCode` 后，按发布路径保存并清定义缓存，Match 才能读到新值。

---

## 8. 修订

| 日期 | 说明 |
|------|------|
| 2027-01-01 | 首版：实例 `biz*`、`AppType`、`GroupCode`、节点 `bizStage`/`bizState`/`bizCode` 的界面、存储、匹配与划界 |
| 2027-01-01 | §0 按组展开参数目录；每个参数单列功能界面、用途设定、存储与引擎态度 |
