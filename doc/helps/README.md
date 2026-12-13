# sailflow · doc/helps

用户指南与使用教程（面向接入与日常开发）。设计论证、能力基线、分期落地记录仍在 [../sail/](../sail/)。

| 文档 | 用途 |
|------|------|
| [博文-AI时代为什么还要写工作流引擎.md](./博文-AI时代为什么还要写工作流引擎.md) | **动机篇博文底稿**：授权 / .NET 缺口 / 企业引擎教训 / 小内核 / NuGet 纪律 |
| [骨架成型记录.md](./骨架成型记录.md) | **第二篇博文底稿**：骨架立住 → **1.0.0 正式版**；联调与测试 backlog 另开 |
| [解说-OA动词齐备与初测.md](./解说-OA动词齐备与初测.md) | **第三篇博文底稿**：办理动词齐备 + 简单流转初测（含并加签/转办） |
| [解说-动作骨架与同事务.md](./解说-动作骨架与同事务.md) | **第四篇·技术圈**：动作骨架三族、同事务信封、Sync 自锁与可观测、加签席位子堆栈 |
| [对标flowable-迭代一月进展.md](./对标flowable-迭代一月进展.md) | **第五篇博文底稿**：开源满月进展；对标 Flowable 的定位与诚实对照 |
| [教程-事件体系Gate-Hook-Notifier-Outbox.md](./教程-事件体系Gate-Hook-Notifier-Outbox.md) | Gate / Hook / Notifier / Outbox 完整使用教程（对照已落地 API） |
| [教程-分支条件.md](./教程-分支条件.md) | **分支条件**：生效时机、`UseNextStepRoute` 注册、`SetIfAbsent` / Prepare、API 形态代码 |
| [教程-连线条件与后续节点演算.md](./教程-连线条件与后续节点演算.md) | 连线条件、`IfCondition`、`UseNextStepRoute`、后续演算与网关；与待办人 Filter 边界 |
| [指南-待办人预选场景.md](./指南-待办人预选场景.md) | **发起时预选后续节点办理人**：预选表 + Resolve 骨架 + 宿主 UX；产品专题见 [OA/专题-超前选人.md](../sail/OA/专题-超前选人.md) |
| [指南-样例工程布局.md](./指南-样例工程布局.md) | **根目录 `samples/`**：`demos/miniapi`·`aspmvc`·`oa` + `abouts`；与 `src/samples` 库样例划界 |
| [规划-demos-oa示例.md](./规划-demos-oa示例.md) | **demos/oa** 规划入口（正本 [`samples/demos/oa/规划.md`](../../samples/demos/oa/规划.md)） |
| [解说-办理动词.md](./解说-办理动词.md) | **OA 办理动词全量解说**（通过/驳回/退回/加签三型/转办委派/抄送沟通/撤回重发/管理收口…） |
| [解说-OA委托动词.md](./解说-OA委托动词.md) | **委托一族专项**：转办 / 委派（现行）/ 委托代批（候选）/ 遗留 Entrust；易混与选型 |
| [../sail/theme/专题-办理人权重与委托体系.md](../sail/theme/专题-办理人权重与委托体系.md) | **草案**：办理人 Weight / EffectiveWeight；委托代批与 Leave 计权 |
| [../sail/特性说明-下一节点过滤器.md](../sail/特性说明-下一节点过滤器.md) | 下一跳管道定型与分期（**S0–S2 已落地**） |
