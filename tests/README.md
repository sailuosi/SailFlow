# sailflow · tests

仓库根 `tests/`：全部测试面（单元 / 场景 / 样例外挂控制台），规格文档在 `doc/`。  
产品与引擎规范在 [`../doc`](../doc/README.md)；关联与门禁见 [doc 场景测试关联](../doc/README.md#场景测试关联)。  
场景与单测的主要功能点变化记入仓库根 [`CHANGELOG.md`](../CHANGELOG.md)；引擎包改动记入 [`packfile/CHANGELOG.md`](../packfile/CHANGELOG.md)。

| 路径 | 说明 |
|------|------|
| [doc/](./doc/README.md) | 场景运转等规格真源 |
| [doc/AGENT-接手.md](./doc/AGENT-接手.md) | Agent 最短接手卡 |
| [doc/16-查询与办理页读模型-实施规划.md](./doc/16-查询与办理页读模型-实施规划.md) | 查询与办理页读模型（Q01–Q06） |
| [scenario/](./scenario/README.md) | **场景运转**工程 + 场景包（CLI / xUnit / WPF） |
| [sailflow.engine.tests/](./sailflow.engine.tests/) | 引擎单元/局部契约（xUnit） |
| [Module.External.Tests/](./Module.External.Tests/) | `samples/demos/hooks` 控制台联调（Supabase 等；非 CI 主路径） |

## 质量门禁

引擎 / OA 动词 / 插槽 / 表语义 / 业务钩子等**功能改进后**，必须跑通全部场景套件后再合并：

```bash
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --all-suites
```

单元测试（局部契约，不替代全量场景回归）：

```bash
dotnet test tests/sailflow.engine.tests/sailflow.engine.tests.csproj -f net8.0
```

单场景或单套件调试：

```bash
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --suite engine --scenario S01-linear-approve
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --suite engine --all
```
