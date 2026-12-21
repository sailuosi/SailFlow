# sailflow 仓库更新日志

本文件记录**未纳入引擎 NuGet 打包**的主要功能点变化：场景测试、单元测试、Demo、文档、样例宿主等。

引擎包（`sailflow.pure` / `sailflow.ext` / `sailflow.biz`）的修改一律记入 [`packfile/CHANGELOG.md`](./packfile/CHANGELOG.md)；同一改动若既动引擎又动场景或 Demo，两边各记各的影响面。

## 记录规则

- 只记主要功能点：新场景覆盖、Demo 可感知能力、测试门禁口径、接入文档结论变化。
- 不记琐碎排版、无行为注释、与功能无关的文件搬迁细节。
- 未进正式三包的 `src/core/ext/graph` 若有功能变化，记在本文件。
- 当前未发版内容写在 `[Unreleased]`。引擎发版不强制收口本文件；需要对照时按日期或对应引擎版本补一节。

## [Unreleased]

### 场景

- 新增 **S77 并行加权票签**、**S78 串行加权票签**：同一节点多人按不同权重投票，同意权达到 60% 后关闭剩余待办并自动进入下一岗。
- 场景 Host 的 actor 支持可选 `weight`，写入 `Performer.Weight`。
- **S50** 扩成串行会签全路径：按顺序出待办，全部办完后自动进入下一岗。
- 场景覆盖计数：engine **81** / bizhooks **10** / xUnit **91**。

### 测试

- 引擎单测补 `Collaborate_Rate06_Weight06_Is_Passed`，钉住 `completeRate=0.6` 且同意权恰好 `0.6` 时应判定通过。

### Demo

- **OA Demo**：发起页组合（收款等业务发起对话框与开始门闸）、办理页流程进度展示、CRM 产品与分类维护。
- **ERP Demo**：修正流程启动与业务单据接线，发起、办理与库存过账按单据走通。

## [1.0.5] - 2026-12-19

与引擎 NuGet **1.0.5** 同期的仓库基线。此后场景、Demo 等主要功能点从本节之上的 `[Unreleased]` 起记。
