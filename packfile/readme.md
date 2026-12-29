# sailflow

**English:** sailflow is a plugin-style .NET workflow engine for **.NET 6 / 8 / 10**, with pluggable capabilities via `UseXxx`, multi-database access through **mooSQL**, and clear **pure / ext / biz** layering.

**中文：** sailflow 是面向 .NET 6 / 8 / 10 的插件式流程引擎：通过 `UseXxx` 挂载能力、经 **mooSQL** 适配多数据库，并按 **pure / ext / biz** 分层。

> **Current / 当前版本：`1.0.7`**（2026-12-29 本地包）。版本号由仓库根 `Directory.Build.props` 的 `VersionPrefix` 统一控制。未推送到 nuget.org 时，从仓库根 `release/` 取包。

> **Changelog：** 凡纳入本三包的修改，必须记入 [doc/CHANGELOG.md](../doc/CHANGELOG.md)。场景、Demo 等未进包改动见仓库根 [CHANGELOG.md](../CHANGELOG.md)。

## Links / 链接

|                        |                                                          |
| ---------------------- | -------------------------------------------------------- |
| **Source / 源码**        | sailflow 仓库                                              |
| **Documentation / 文档** | 仓库内 `doc/sail/`                                          |

## Install / 安装

多数宿主直接引用组合根包：

```bash
dotnet add package sailflow.biz --version 1.0.7 --source ./release
```

只要引擎骨架（无 MQ / 脚本 / 规则等重依赖）：

```bash
dotnet add package sailflow.pure --version 1.0.7 --source ./release
```

可选实现层（含产品默认 ext 集合）：

```bash
dotnet add package sailflow.ext --version 1.0.7 --source ./release
```

## Packages / 包说明

正式版发布 **3 个聚合包**（多 DLL 入同一 nupkg）。叶子工程（`sailflow.engine` 等）**不单独发包**。

| NuGet 包名 | Role / 说明 |
| ---------- | ----------- |
| **sailflow.pure** | 框架内核：basis / baseHub / AI / engine / assignee / join / runtime；依赖 **mooSQL.Ext** |
| **sailflow.ext** | 可选实现：action / msg / bizRule / form / resource / localize / data（含 IronPython、RabbitMQ、NRules 等） |
| **sailflow.biz** | 产品组合根：biz / biz.AI / biz.docs / biz.query；推荐宿主入口 |

依赖关系：

```text
Host → sailflow.biz → sailflow.ext → sailflow.pure → mooSQL.Ext
```

**未纳入正式发包**：`sailflow.graph`、`samples/demos/hooks`、测试项目。

> 注意：全仓默认 `IsPackable=false`，请勿对叶子工程执行 `dotnet pack`。

## Pack (maintainers) / 打包

在仓库根目录：

1. 确认 `Directory.Build.props` 中 `VersionPrefix`（当前 **1.0.7**）。
2. 按 pure → ext → biz 顺序打包（跨层用可发包 `ProjectReference`，pack 时自动写成包依赖；不必先有同版本 nupkg）。`pack/Directory.Build.props` 为各 Pack 工程隔离 `obj/bin`，避免同目录多 csproj 共用 `project.assets.json` 导致 nuspec 依赖丢失。

```bash
dotnet pack pack/sailflow.pure.Pack.csproj -c Release
dotnet pack pack/sailflow.ext.Pack.csproj -c Release
dotnet pack pack/sailflow.biz.Pack.csproj -c Release
```

`nuget.config` 中的 `./release` 仍可用于本地验包/推送前自测。

输出目录：仓库根 `release/`（例如 `sailflow.pure.1.0.7.nupkg`、`sailflow.ext.1.0.7.nupkg`、`sailflow.biz.1.0.7.nupkg`）。

从 1.0.6 升到 1.0.7 的存量 SQL Server 库执行 [`doc/sail/sql/2026-12-29-1.0.6-to-1.0.7.sql`](../doc/sail/sql/2026-12-29-1.0.6-to-1.0.7.sql)。OA 样例也可在 `/dev/dbinit.html` 对 sail 域增量补表补列。不要在请求路径自动跑升级脚本。

推送到 NuGet 源（示例，按需替换）：

```bash
dotnet nuget push release/sailflow.*.1.0.7.nupkg --source https://api.nuget.org/v3/index.json --api-key <KEY>
```
