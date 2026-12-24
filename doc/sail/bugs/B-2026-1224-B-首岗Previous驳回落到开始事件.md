# B-2026-1224-B · 首岗 Previous 驳回落到开始事件

> 状态：**已关闭**（2026-12-24；钉住场景 S87 已转绿，对照 S16）  
> 发现场景：`S87-reject-first-previous`（对照 `S16-sendback-no-target`）  
> 产品口径：驳回 Previous = 上一**办理**节点；办理人不选目标。首岗没有上一办理节点时应失败。退回见要素表 / `S16`：开始节点不可退回。

---

## 1. 触发条件

- 直线流程，当前打开待办在首个人工岗。
- 对该待办执行 Previous 驳回（默认模式，办理人不选目标）。
- 首岗之前只有已走过的开始事件，没有上一办理节点。

对照：同一首岗上 SendBack 见 `S16`，开始节点不可退回，命令失败。

## 2. 现象

直线首岗上 Previous 驳回**成功**，没有 `RejectTargetMissing`。首岗待办被办结，流程仍 `Running`，并在开始事件上给发起人开待办。

场景 Host 扫打开待办时排除 Start 节点，表面像待办清零；根因是引擎把开始事件当成了驳回落点。

`S87` 期望：命令失败、待办仍在首岗办理人。实际：命令成功，首岗离开，开始事件出现 Waiting 待办。

## 3. 影响

首岗驳回会把实例停在开始事件待办上，办理台与 Host 若过滤 Start 节点会表现为「没人可办」。Leave 否决若发生在首岗且 RejectMode=Previous，也会走同一解析。

## 4. 运行证据

保留实例：流程 `Running`；`UserTask_1` 待办 `Completed`；`StartEvent_1` `Ready`，待办办理人为发起人。

## 5. 代码落点

`RejectTargetResolver.ResolvePrevious` 使用 `PreviousStepChecker.GetPreviousActivityInstanceList`。该方法沿轨迹找前驱，跳过并展开网关，**不排除开始事件**。

首岗的唯一前驱是已办结的 `StartEvent_1`，`EndedUserId` 为发起人。解析器因此当成合法上一节点。错误文案写的是 “no previous **task** activity”，没有真正校验人工岗。

退回路径会把 `StartNode` 判为无效前置（`IsInvalidStepsInPrevousActivityList`）。`S16` 首岗 SendBack 失败。驳回没有做同样过滤。

## 6. 关闭结论

Previous 沿轨迹前驱跳过网关与非工作项，落到唯一上一办理节点。只剩开始事件时 `RejectTargetMissing`。`S87` 首岗 Previous 驳回失败，待办仍在首岗；`S16` 仍失败。
