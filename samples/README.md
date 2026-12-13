# samples/

仓库根样例树。正式能力契约见 `doc/sail/`；布局说明见 [指南-样例工程布局.md](../doc/helps/指南-样例工程布局.md)。

| 目录 | 用途 |
|------|------|
| [demos/](./demos/) | 可运行宿主：`miniapi`（极简）、`aspmvc`（占位）、`oa`（**sleveen-oa**） |
| [shared/](./shared/) | 跨 demo 共用：`designer-core`、`fixtures`（外层 API / 页面壳不共用） |
| [abouts/](./abouts/) | 场景旁白与对照（非产品规范） |

库级演示程序集仍在 `src/samples/`（如 `sailflow.external`），勿与本树混淆。

解决方案：`Samples.slnx`（含 miniapi、oa）。
