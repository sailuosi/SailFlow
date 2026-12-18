# 专题 · AI 代审与 AI 路由决策（讨论稿）

> 状态：**讨论稿 / 未升格**（2026-12-10）  
> 用途：特性设计——将「AI 参与流转」拆成两条已有管道上的能力：**分支能不能走**、**人任务要不要由 AI 代办**；明确挂点，以及与 AutoApprove / Notifier / AI 活动节点的边界。  
> 关联：  
>
> - [专题-流转代理与身份.md](./专题-流转代理与身份.md)（办结身份 / EndType；**不**扩 TaskState）  
> - [特性说明-下一节点过滤器.md](../特性说明-下一节点过滤器.md)（Prepare / Evaluator / Filter）  
> - [特性说明-待办人管道.md](../特性说明-待办人管道.md) §11.3（AutoApprove Hook + Job）  
> - [OA/专题-待办推送.md](../OA/专题-待办推送.md)（Notifier 旁路；机制可类比、语义不同）  
> - [helps/教程-事件体系Gate-Hook-Notifier-Outbox.md](../../helps/教程-事件体系Gate-Hook-Notifier-Outbox.md)  
> - [业务管道特性设计.md](../业务管道特性设计.md)（`UseBizAI` / `AIServiceNode`）

---

## 0. 一句话

**AI 路由 = 另一种条件求值器；AI 代审 = 建 Waiting 待办后入队，由 Job 问模型再走同一完成通道。不另立统一 AI 审批总线，也不把代审塞进待办推送。**

---

## 1. 结论先行

| 能力 | 语义 | 挂点 | 孪生已有物 |
|------|------|------|------------|
| **AI 路由决策** | 条件/包容支：「这条支路能不能用」 | `UseNextStepRoute` → **`IConditionEvaluator`**（可选再辅 Filter） | LINQ / 表达式 Evaluator |
| **AI 代审** | 人任务席位：模型建议通过/拒绝后代办结 | 发送成功 Hook 入队 → **Job** → `RunProcess` / 拒绝命令 | AutoApprove 锚点 Job |
| **AI 活动节点** | 图上独立自动活动 | `AIServiceNode` + `UseBizAI` / `IAiNodeExecutor` | 自动活动 Mediator（**≠ 代审**） |

```text
AI 参与流转
  ├─ 路由决策  → IConditionEvaluator（支路能不能用）
  └─ 人席代审  → Outbox + Job + 完成通道（AI 身份）
```

身份、审计、不扩 `TaskState` 的口径见 [流转代理与身份](./专题-流转代理与身份.md)；本篇只定 **挂哪条管道**。

---

## 2. 能力一：AI 路由决策 ≈ 条件求值器

### 2.1 同一能力

「这条支路能不能用」——表达式与 AI 回答的是**同一问题**，只是求值器不同。

```text
条件袋 / 流程变量（原本喂给表达式的参数）
        │
        ├─ LINQ / 连线表达式 Evaluator  → true / false
        └─ AI Condition Evaluator       → true / false
              └─ null → 交下一 Order（失败降级回表达式）
```

契约已有：`IConditionEvaluator.TryEvaluate(ConditionEvaluateContext) → bool?`（`null ≠ false`）。

### 2.2 挂法建议

| 项 | 建议 |
|----|------|
| 主挂点 | **Evaluator**（按支路 / 连线求值） |
| Prompt / 模型配置 | 节点或连线扩展配置（宿主读配置调模型；引擎不绑死某家模型） |
| 降级 | 超时 / 低置信 / 解析失败 → `null`，链上下一 Evaluator（常为 LINQ）收口 |
| Filter | 权限裁剪、隐藏非法支；**不**用 Filter 代替字段分流表达式（见下一节点过滤器 N1 / N6） |
| 预览 ≡ 发送 | 与现网 NextStep 管道同源；AI Evaluator 若启用，预览也会走（须可观测、可关） |

### 2.3 注意

- **时延**：同步调模型会拖慢「选下一跳」；须超时、白名单流程、或仅发送路径启用（开放问题）。  
- **And 必达支**：Filter **禁止**静默删支；AI 也不得借 Filter 拆掉并行必达语义。  
- **包容多支**：若一次决策多条出口，可映射为多次 `true` 或单独包容策略；首版可只做条件单选支 `bool`。

---

## 3. 能力二：AI 代审 ≈ AutoApprove 同构，不是 Notifier

### 3.1 主路径形状

```text
创建目标任务（正常 Waiting，留痕迹；席仍为人 Sign*）
  → 可选：Performer/策略打 TaskType=AI（预期执行者；与 SignKind 正交，见属性含义界定）
  → 检查节点是否配置 AI 代审策略
  → 有则入 Outbox（与发送同库事务；Kind 候选 AiApprove 或复用扩展锚点）
  → Drain / 任务池认领
  → 调模型（PASS / REJECT + advice + confidence）
  → 置信够 → RunProcess / 拒绝命令（EndedUserId = AI 主体；意见进变量）
  → 不够 / 失败 → 待办保留，转人工（可将 TaskType 回落 Human）
```

与同人/超时自动过一致：**Hook 只入队，禁止在 Resolver / Filter / Sync Hook 内嵌套二次 `RunProcess`。**  
（按 `TaskType` 分流的调度工人可后做；本波仅码表与落库字段就绪。）

触发事件建议对齐 AutoApprove：`OnProcessStarted` / `OnProcessContinued` / `OnProcessResent`；**不**订退回等，避免落点自动再批回来。

### 3.2 与待办推送：机制像、语义不像

| | 待办推送 `ITaskNotifier` | AI 代审 Job |
|--|--------------------------|-------------|
| 入队时机 | 待办生命周期旁路 | 发送成功后（有 Waiting 待办） |
| 外部调用 | HTTP / SMTP / IM | 模型 API |
| 失败 | 通道失败；流程已走完 | **待办保留**给人办 |
| 成功 | 多一条日程/邮件 | **办结任务、推进流程** |
| Outbox Kind | `TaskNotify` | **勿**冒充 Notify；用 AutoApprove 同构或独立 `AiApprove` |

口诀：**都是调接口 + 队列；推送不改流程，代审会改流程。**

### 3.3 审计字段（候选）

写入流程变量或批示扩展，**不**塞进 `Msg` 冒充人填意见：

- `_ai_advice` / `_ai_decision` / `_ai_confidence`  
- `_ai_model` / tokens / 耗时（可选）  
- 低置信 / 降级原因（可选 `_ai_fallback`）

办结身份与 `EndType`（`AiPass` / `AiReject` 等）见身份专题。

---

## 4. 三线分离（勿混）

```text
AI 路由决策     NextStep Evaluator          「支路能不能用」
AI 代审         Hook 入队 + Job + 完成通道   「人席位由谁办结」
AI 活动节点     AIServiceNode + IAiNodeExecutor 「图上自动活动」
待办推送        ITaskNotifier               「旁路通知」
推进前卡控      IFlowGate                   「能不能发」
```

| 做 | 不做 |
|----|------|
| 分支 AI 实现为 `IConditionEvaluator` | **不**另立统一「AI 审批」总线捆路由+代审 |
| 节点 AI 抄 AutoApprove：入队再办结 | **不**把代审注册成 `ITaskNotifier` |
| 低置信保持 Waiting | **不**新增 `TaskState.AiComplete` |
| AI 意见进变量 / 扩展字段 | **不**用 AI 节点类型冒充人任务代审 |
| Gate 只做合规拒绝 | **不**用 Gate 调模型选支或代审 |

---

## 5. 开放问题（立项前再拍）

1. **路由时延**：AI Evaluator 默认同步还是「仅发送启用 / 异步预写条件袋」？预览是否必须同源命中 AI？  
2. **Outbox Kind**：复用 `AssigneeAutoApprove` 扩载荷，还是独立 `AiApprove`（Drain 是否与 AutoApprove 同 Worker）？  
3. **拒绝通道**：模型 REJECT 走现有拒绝/退回哪条命令？与身份专题 `EndType` 一并定。  
4. **配置落点**：BPMN 扩展属性 / 活动 AI 配置表（`sf_act_config`）/ 仅 Host 策略码——与 `UseBizAI` 配置是否共用。  
5. **包容 / 多选出口**：首版是否只支持条件单选；多出口一次决策延后。  
6. **升格落点**：拍板后回写下一节点过滤器（Evaluator 示例）、待办人管道 §11（AI 代审与 AutoApprove 并列）、身份专题；本篇迁 `done/`。

---

## 6. 实施顺序建议（讨论用）

1. **代审竖切**：Host Hook（订 Started/Continued/Resent）+ Outbox + Job 调模型 + `RunProcess`（固定 AI 主体）；对齐 AutoApprove 联调。  
2. **路由竖切**：`IConditionEvaluator` 实现读节点/连线 AI 配置，失败 `null` 回退 LINQ；限白名单流程。  
3. **身份与审计**：稳定 AI 主体键、变量键、可选 `EndType` 码（交身份专题收口）。  
4. **文档升格**：能力基线补一句「AI 代审 / AI 路由挂点」；本篇归档。
