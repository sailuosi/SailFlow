# `components/handle/` — 办理能力

## 意图

待办/详情上的办理交互：操作条、意见墙、常用语、@提及、Scope/候选人/已选办理人等。
路线 2（业务页宿主）与办理壳共用本目录组件，禁止业务页自造 Complete/Reject。

## 约束

- **不含** BPMN 画布与设计器齿轮弹窗（→ `designer`）。
- 选人数据经 `@sail-dialect/adapters/hostUsers`，不在此写死宿主用户表 API。

## 可嵌入件（W-F3）

| 组件 | 用途 |
|------|------|
| `SailOperationBar` | 同意/驳回/转办等办理动词 |
| `SailOpinionWall` | 批示 |
| `SailTaskTimeline` | 活动流转时间线 |
| `SailTaskHandleKit` | 上述三者组合：业务页传入 `taskId`/`processInstanceId` 即可办结 |

样板：`TimeOffDetailPage` 在 query 带 `taskId` 时嵌入 `SailTaskHandleKit`。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| 原 `runtime/*` 办理组件、`PerformerPicker`、办理态 FormRender | `SailDesignerToolbar`、节点配置面板 |
| 发起预选若偏办理态可放这；偏设计配置 → designer/preselect | 管理端实例运维浮窗 → `shared/ops` |
