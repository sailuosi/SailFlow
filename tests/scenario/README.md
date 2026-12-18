# sailflow · scenario 测试项目

场景运转层代码与数据包。规格见 [../doc/](../doc/README.md)。

```text
tests/scenario/
├── sailflow.scenario.core/
├── sailflow.scenario.engine/
├── sailflow.scenario.cli/
├── sailflow.scenario.slnx
├── scenarios/                 # 一场景一目录
└── .runs/                     # 共用 SQLite（gitignore）
```

```bash
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --suite engine --all
```

当前 engine 场景：`S01`、`S07-reject`、`S08-sendback-resend`、`S12-branch-condition`、`S12b-branch-high`、`C01-signforward-before`。
