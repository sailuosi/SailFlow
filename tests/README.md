# sailflow · tests（场景运转层）

本目录与 `src/tests/` **并列**：放**场景运转**工程与数据包（规划中），不是单元测试替代品。

| 路径 | 说明 |
|------|------|
| [doc/](./doc/README.md) | **规格真源**（已落文档；实现前必读） |
| [doc/AGENT-接手.md](./doc/AGENT-接手.md) | 新会话 / Agent 最短接手卡 |
| `sailflow.scenario.*` | 代码工程（按 doc 分期创建） |
| `scenarios/` | 场景数据包（按 doc 创建） |
| `.runs/` | 共用 SQLite（如 `scenario.db`）与报告（gitignore，勿提交） |

单元测试仍在：`src/tests/sailflow.engine.tests`。
