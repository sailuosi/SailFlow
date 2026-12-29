# sailflow · doc/skills

面向**宿主项目 Agent / 开发者**的接入技能包。现行引擎契约仍以 [`doc/sail/`](../sail/) 为准；本目录把「宿主怎么接」收成可被 Cursor Skill 发现的短指令。

**版本口径：1.0.7**（与本地包 / 能力基线一致）。

---

## 技能一览

| 技能目录 | 何时启用 |
|----------|----------|
| [sailflow-host](./sailflow-host/SKILL.md) | **总入口**：任务涉及接入 / 改造 / 排查 sailflow 时先读 |
| [sailflow-bootstrap](./sailflow-bootstrap/SKILL.md) | 安装包、DI、`SailClientBuilder`、Schema、最小可跑 |
| [sailflow-capability-pack](./sailflow-capability-pack/SKILL.md) | 新增 `UseXxx` 能力包、组合根挂载 |
| [sailflow-runtime-commands](./sailflow-runtime-commands/SKILL.md) | 发起 / 通过 / 驳回 / OA 办理动词 / `RunBuilder` |
| [sailflow-events](./sailflow-events/SKILL.md) | Gate / Hook / Notifier / Outbox Drain |
| [sailflow-assignee](./sailflow-assignee/SKILL.md) | 待办人 Resolve / Filter / Leave / 组织 Lookup |
| [sailflow-biz-form](./sailflow-biz-form/SKILL.md) | 业务单挂流程、审批门面、状态回写 |
| [sailflow-next-step](./sailflow-next-step/SKILL.md) | 连线条件、`UseNextStepRoute`、候选支过滤 |
| [sailflow-red-lines](./sailflow-red-lines/SKILL.md) | 分层红线、Code Review 清单、常见反模式 |

---

## 宿主如何挂载

本仓库把技能放在 `doc/skills/`（文档树，随引擎版本演进）。宿主可选其一：

1. **符号链接 / 拷贝**到宿主 `.cursor/skills/<name>/`（推荐：按需拷贝用到的技能）  
2. 在宿主 `AGENTS.md` / `.cursor/rules` 写明：涉及流程时先读 `<sailflow-repo>/doc/skills/sailflow-host/SKILL.md`  
3. 个人 Agent Store 放入常用入口技能，`description` 保留触发词

最小挂载建议（新产品宿主）：

```text
.cursor/skills/
├── sailflow-host/
├── sailflow-bootstrap/
├── sailflow-capability-pack/
├── sailflow-runtime-commands/
├── sailflow-events/
├── sailflow-biz-form/
└── sailflow-red-lines/
```

对照样例：

- 极简可跑：`samples/demos/miniapi`
- 产品宿主标杆：仓外 `sleveen-admin`（`doc/sailflow-host-capability-pack.md` 等）

---

## 与正式文档分工

| 读什么 | 用途 |
|--------|------|
| 本目录 `SKILL.md` | Agent 执行步骤、选型、骨架代码 |
| [`doc/helps/`](../helps/) | 人读教程 / 指南 |
| [`doc/sail/`](../sail/) | 能力基线、OA 专题、theme、设计论证 |
| [`packfile/readme.md`](../../packfile/readme.md) | NuGet 包边界 |

技能内链接优先指向仓库相对路径；宿主拷贝技能后若断链，回 sailflow 仓打开对应 `doc/` 文件。

---

## 修订

| 日期 | 说明 |
|------|------|
| 2026-12-10 | 初版：九技能包 + 宿主挂载说明 |
| 2026-12-23 | 版本口径升 **1.0.6**；bootstrap 包版本、runtime-commands 动词表、events 补 `ITasksNotifier` / `OnTaskReopened` |
| 2026-12-29 | 版本口径升 **1.0.7**；bootstrap 包版本与存量升级脚本对齐本地包 |
