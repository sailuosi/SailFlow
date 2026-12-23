# `components/handle/` — 办理能力

## 意图

待办/详情上的办理交互：操作条、意见墙、常用语、@提及、Scope/候选人/已选办理人等。
路线 2（业务页宿主）与办理壳共用本目录组件，禁止业务页自造 Complete/Reject。

**不含业务单据表单。** FormBind `viewType=component` 指向业务侧 `Page/Biz_*Handle` + `VC/HandleVC`（与菜单 / 门户 `Biz_` / `Page` / `VC_` / `vc*` 范式一致），不放在本目录。

## 约束

- **不含** BPMN 画布与设计器齿轮弹窗（→ `designer`）。
- 选人数据经 `@sail-dialect/adapters/hostUsers`，不在此写死宿主用户表 API。

## 可嵌入件

| 组件 | 用途 |
|------|------|
| `SailProcessHandle` | 整页办理壳（顶栏、工具栏、Tab）。默认按 FormBind 渲染业务表单或动态表单；业务页用 `#form` 替换表单主体 |
| `SailProcessDiagramViewer` | 流程图；传入 `xml` + `activityInstances`，悬停节点看办理轨迹 |
| `SailProcessRecordPanel` | 流程记录。传入实例/意见，或只传 `processInstanceId`（可选 `taskId`）自拉 |
| `SailProcessRelationPanel` | 关联流程列表；`processInstanceId`，`readonly` 只读 |
| `useSailHandleWorkbench` | 工作台加载与派生状态；入参 `taskId` / `processInstanceId`，不绑死 route |
| `SailOperationBar` | 同意/驳回/转办等办理动词 |
| `SailOpinionWall` | 批示 |
| `SailTaskTimeline` | 活动流转时间线（业务页嵌入） |
| `SailTaskHandleKit` | 操作条、批示墙、时间线组合：业务页传入 `taskId`/`processInstanceId` 即可办结 |

样板：`TimeOffDetailPage` 在 query 带 `taskId` 时嵌入 `SailTaskHandleKit`；单据区用同域 `VC_Sa_TimeOffHandle`。

路由页 `SailProcessDetailPage` 从 route 取 ID 后渲染 `SailProcessHandle`。

独立块示例：

```vue
<SailProcessDiagramViewer :xml="xml" :activity-instances="list" />
<SailProcessRecordPanel :process-instance-id="pi" />
<SailProcessRelationPanel :process-instance-id="pi" readonly />
```

业务自定义表单页与待办办理页同构：

```vue
<SailProcessHandle :process-instance-id="pi" :task-id="taskId">
  <template #form="{ bizPk, canHandle, setFormRef }">
    <MyBizForm :ref="setFormRef" :biz-pk="bizPk" :disabled="!canHandle" />
  </template>
</SailProcessHandle>
```

`#form` 只替换「审批详情」里的表单主体；附件、批示墙、其它 Tab 仍由壳提供。业务表单需暴露 `validate()`（与 `SailFormRender` 同契约），供办理提交前校验。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| 办理壳、流程图、流程记录、关联流程、办理组件、`PerformerPicker`、办理态 FormRender | 业务 `Biz_*Handle` / `VC_*Handle`（跟业务模块） |
| 发起预选若偏办理态可放这；偏设计配置 → designer/preselect | 管理端实例运维浮窗 → `shared/ops` |
| | BPMN 画布与设计器齿轮弹窗 → `designer` |
