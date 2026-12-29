# sailflow · doc

文档按**读者角色**与**成熟度**分仓；现行可执行规范以 `sail/` 为准。**版本口径：1.0.7**（2026-12-29 本地包；裂变模式与席位表态、信号消费账本、轨迹接收人快照纳入本版）。

| 目录 | 面向 | 用法 |
|------|------|------|
| [sail/](./sail/) | 引擎演进、宿主接线 | **现行规范**；特性说明 / OA 专题 / theme / 设计 / 活动清单 |
| [helps/](./helps/) | 接入、日常开发、对外叙事 | 教程 / 指南 / 博文底稿；细节回链 `sail/` |
| [skills/](./skills/) | 宿主 Agent / 接入执行 | **Cursor Skill 包**：Bootstrap / UseXxx / 命令 / 事件 / 算人 / 业务门面 / 红线 |
| [audit/](./audit/) | 决策前对照 | **只读**；拍板后再进 `sail` 草案或行动计划 |
| [CHANGELOG.md](./CHANGELOG.md) | 引擎发包 | 纳入 `sailflow.pure` / `ext` / `biz` 的修改必须记入 |

速览：

- **场景运转测试**（规格 + 工程 + 门禁）→ 下文「场景测试关联」与 [../tests/doc/README.md](../tests/doc/README.md)
- 能力契约入口 → [sail/特性说明-引擎能力基线.md](./sail/特性说明-引擎能力基线.md)
- 能力成熟度雷达（文档梳理）→ [sail/目录-能力成熟度.md](./sail/目录-能力成熟度.md)
- 用户指南索引 → [helps/README.md](./helps/README.md)
- **宿主接入 Skill** → [skills/README.md](./skills/README.md)（总入口 [skills/sailflow-host](./skills/sailflow-host/SKILL.md)）
- 产品壳（菜单 / Host API / UX）→ 宿主仓 `sleveen-admin/doc/sailflow-features.md`

`sail/` 内分层：`特性说明` → `OA/`（产品策略）→ `theme/`（内部怎么做）→ `talk/`（未升格）→ `progress/` / `done/`（落地与归档）。

---

## 场景测试关联

`doc/sail`（及本树其它规范）描述**引擎应有何行为**；仓库根 [`tests/`](../tests/README.md) 用场景包**可重复验证**这些行为。二者关系：

| 区域 | 职责 |
|------|------|
| `doc/sail` / `doc/helps` / `doc/skills` | 产品语义、接入与 Agent 执行规范；场景断言须对齐其口径，不在测试树另造动词定义 |
| [`tests/doc`](../tests/doc/README.md) | 场景运转层规格（架构、数据包、生命周期、覆盖面、Agent 接手） |
| [`tests/scenario`](../tests/scenario/README.md) | 实现：CLI / xUnit / 可选 WPF；套件 `engine` + `bizhooks` |
| [`tests/sailflow.engine.tests`](../tests/sailflow.engine.tests/) | 单元/局部契约；与场景层互补，**不**替代全量场景回归 |

**门禁：** 凡改动引擎能力、办理动词、插槽、表终态或业务钩子语义的功能改进，合并前须跑通全部场景套件：

```bash
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --all-suites
```

覆盖矩阵与缺口见 [tests/doc/14-场景覆盖面.md](../tests/doc/14-场景覆盖面.md)；失败取证可开 WPF 壳或 CLI `--keep`（见 [13-调试工作台互操作.md](../tests/doc/13-调试工作台互操作.md)）。
