# demos · 可运行宿主

| 子目录 | 形态 | 状态 |
|--------|------|------|
| [miniapi/](./miniapi/) | `backend/` Minimal API + `frontend/` 薄页面壳 | **可运行** |
| [aspmvc/](./aspmvc/) | ASP.NET MVC（或 Razor Pages） | 占位 |
| [oa/](./oa/) | 薄 Admin 壳 + 工作流/CRM/ERP（FormBiz） | **W0–W2 可运行**（[规划](./oa/规划.md) · [README](./oa/README.md)） |
| [hooks/](./hooks/) | Gate/Hook/Notifier/LocalService/审批门面等宿主扩展写法 | 库样例程序集 `sailflow.external`（可引用，非独立站点） |

共用设计器核心与演示 BPMN 在 [`../shared/`](../shared/)；各 demo 的 API 与页面容器自备、不互相引用。约定见 [指南-样例工程布局.md](../../doc/helps/指南-样例工程布局.md) §3。