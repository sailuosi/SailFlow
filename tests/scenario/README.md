# sailflow · scenario 测试项目

场景运转层代码与数据包。规格见 [../doc/](../doc/README.md)；与引擎文档的关联与门禁见 [../../doc/README.md#场景测试关联](../../doc/README.md#场景测试关联)。

**功能改进后必须全量回归：**

```bash
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --all-suites
```

```text
tests/scenario/
├── sailflow.scenario.core/      # Loader / Runner / Assertor / Schema
├── sailflow.scenario.engine/    # Host + 表断言 + 动词
├── sailflow.scenario.bizhooks/  # 钩子账本套件
├── sailflow.scenario.cli/       # 主入口
├── sailflow.scenario.tests/     # xUnit 包装（跳过 experimental）
├── sailflow.scenario.wpf/       # 可选壳（只调 Runner）
├── schemas/scenario.schema.json
├── sailflow.scenario.slnx
├── scenarios/                   # 一场景一目录
└── .runs/                       # 共用 SQLite（gitignore）
```

## 常用命令

```bash
# 引擎 / 全套件
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --suite engine --all
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --all-suites

# 标签 / 并行（每 worker 独立库）
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --suite engine --all --tag signforward
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --all-suites --parallel 2

# 包校验 / 快照起跑
dotnet run --project tests/scenario/sailflow.scenario.cli -- validate --all-suites
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --suite engine --scenario S01-linear-approve --write-snapshot

# xUnit
dotnet test tests/scenario/sailflow.scenario.tests --filter "Suite=Engine"
```

## 场景清单

| 套件 | 场景 |
|------|------|
| engine | `S01` / `S03` / `S05` / `S07` / `S08` / `S10` / `S11` / `S12` / `S12b` / `S13` / `S15` / `S16` / `S18` / `S19` / `S20` / `S23` / `S24` / `S28`–`S76` / `C01`–`C05` / `Q01`–`Q06`（`--all` 79；跳过 `S01b`） |
| engine (experimental) | `S01b-resume-approve`（中途快照；`--all` / xUnit 跳过） |
| bizhooks | `H01`–`H10`（Status/Finish、Gate、Notifier、Sync、抑制、Consult） |

阶段 0–4 交付与判据 → [../doc/10-落地分期.md](../doc/10-落地分期.md)。  
调试工作台互操作 → [../doc/13-调试工作台互操作.md](../doc/13-调试工作台互操作.md)。  
动词 / Leave / 拓扑 / 专题覆盖面 → [../doc/14-场景覆盖面.md](../doc/14-场景覆盖面.md)。
