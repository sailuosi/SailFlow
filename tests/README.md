# sailflow · tests

仓库根 `tests/`：与 `src/tests/` **并列**，按**独立测试项目**分子目录；规格文档在 `doc/`。

| 路径 | 说明 |
|------|------|
| [doc/](./doc/README.md) | 场景运转等规格真源 |
| [doc/AGENT-接手.md](./doc/AGENT-接手.md) | Agent 最短接手卡 |
| [scenario/](./scenario/README.md) | **场景运转**工程 + 场景包 |
| （预留）其它子目录 | 后续独立测试项目 |

```bash
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --suite engine --scenario S01-linear-approve
```

单元测试仍在：`src/tests/sailflow.engine.tests`。
