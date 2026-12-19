# samples/

仓库根样例树。正式能力契约见 `doc/sail/`；布局说明见 [指南-样例工程布局.md](../doc/helps/指南-样例工程布局.md)。

| 目录 | 用途 |
|------|------|
| [demos/](./demos/) | 可运行宿主与扩展写法样例 |
| [demos/hooks/](./demos/hooks/) | Gate/Hook/Notifier/LocalService/审批门面等**宿主侧写法**（程序集 `sailflow.external`） |
| [shared/](./shared/) | 跨 demo 共用：`designer-core`、`fixtures` |
| [abouts/](./abouts/) | 场景旁白与对照（非产品规范） |

解决方案：`Samples.slnx`（含 miniapi、oa、hooks）。
