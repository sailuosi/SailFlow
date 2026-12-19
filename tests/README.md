# sailflow · tests

仓库根 `tests/`：与 `src/tests/` **并列**，按**独立测试项目**分子目录；规格文档在 `doc/`。  
产品与引擎规范在 [`../doc`](../doc/README.md)；二者关联与门禁见 [doc 场景测试关联](../doc/README.md#场景测试关联)。

| 路径 | 说明 |
|------|------|
| [doc/](./doc/README.md) | 场景运转等规格真源 |
| [doc/AGENT-接手.md](./doc/AGENT-接手.md) | Agent 最短接手卡 |
| [scenario/](./scenario/README.md) | **场景运转**工程 + 场景包 |
| （预留）其它子目录 | 后续独立测试项目 |

## 质量门禁

引擎 / OA 动词 / 插槽 / 表语义 / 业务钩子等**功能改进后**，必须跑通全部场景套件后再合并：

```bash
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --all-suites
```

单场景或单套件调试：

```bash
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --suite engine --scenario S01-linear-approve
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --suite engine --all
```

单元测试仍在：`src/tests/sailflow.engine.tests`（局部契约，不替代本层全量场景回归）。
