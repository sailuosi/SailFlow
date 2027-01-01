# demos/miniapi

极简宿主样例。后端 / 前端各自独立目录。

> 状态：**可 `dotnet run`**

```text
miniapi/
├── backend/     # ASP.NET Minimal API（含 wwwroot 静态托管）
├── frontend/    # Vite + Vue 页面壳
└── README.md
```

## 演示点

1. `SailClient` 挂载：本地包 `sailflow.biz` **1.0.7-bizfacade.1**（仓库根 `release/`）+ `UseDatabase` / `UseBizAssignees` / `UseForm` + demo `IResourceService` + 自有 `UseDemoSchema`（不引用本仓 src / `sailflow.external`）
2. 定义：保存 / 查询 BPMN；从 `samples/shared/fixtures` 切换导入宿主样例（含 `backend/sailflow/samples` 的 logic / business / seed）
3. 运行：发起 → **我的待办 / 已办** 列表 → **办理页**（工具栏 + 表单区 + 流程记录轨迹）
4. 设计器：共用 [`samples/shared/designer-core`](../../shared/designer-core/README.md)；页面壳与 API 为本 demo 独占

非目标：宿主完整 `SailOperationBar` 全动词、form-create 动态表单、流程图 Viewer、门户推送、真实 MQ。

## 流程样例切换

来源：`samples/shared/fixtures/`（宿主 `sleveen-admin/backend/sailflow/samples` 的 BPMN + `demo-linear.bpmn`）。

| API | 说明 |
|-----|------|
| `GET /api/demo/fixtures` | 列出 key / group / title / processId / available |
| `POST /api/demo/process/import-fixture?key=gateway` | 按 key 导入；缺省 `demo-linear`；`refsubparent` 会先导入子件 |

前端 Run / Designer 页顶部有「流程样例」下拉，导入后 ProcessId 自动对齐目录中的稳定 Guid。

## 运行

```bash
# 后端（可托管已构建的 frontend → wwwroot）
dotnet run --project samples/demos/miniapi/backend/sailflow.demo.miniapi.csproj

# 前端开发（Vite 代理到 :5188）
cd samples/demos/miniapi/frontend
npm install
npm run dev
# 生产静态：npm run build → 输出到 ../backend/wwwroot
```

默认：`http://localhost:5188`（见 `backend/Properties/launchSettings.json`）。

SQLite：`backend/App_Data/sailflow-miniapi.db`（相对 ContentRoot）。连接串见 `backend/appsettings.json` → `DBCoonfig:Connections`。

## 页面

| 路由 | 说明 |
|------|------|
| `/start` | 导入 fixture、发起 |
| `/todo` | 我的待办（办理 → `/handle`） |
| `/done` | 我的已办（查看 → `/handle?mode=done`） |
| `/handle?taskId=` | 办理/查看：工具栏（同意/驳回）、审批详情表单区、流程记录时间线 |

## 冒烟（API）

```bash
curl -X POST http://localhost:5188/api/demo/schema/ensure
curl http://localhost:5188/api/demo/fixtures
curl -X POST "http://localhost:5188/api/demo/process/import-fixture?key=demo-linear"
curl -X POST http://localhost:5188/api/demo/runtime/start \
  -H "Content-Type: application/json" \
  -d '{"processId":"b1e0e001-5eed-4000-8000-0000000000d1","assigneeUserId":"demo-alice","assigneeUserName":"Alice"}'
curl "http://localhost:5188/api/demo/runtime/tasks?userId=demo-alice"
curl "http://localhost:5188/api/demo/runtime/tasks/done?userId=demo-alice"
# GET /api/demo/runtime/task/{taskId}
# POST /api/demo/runtime/run|reject  { "taskId":"...","comment":"..." }
```

演示用户也可放请求头：`X-Demo-User` / `X-Demo-User-Name`。

## 边界

| 层 | 本 demo | 共用 |
|----|---------|------|
| 外层 API | `backend/Endpoints/` | 否 |
| 页面容器 | `frontend/` | 否 |
| 设计器核心 + 节点弹窗 | alias → `shared/designer-core` | 是 |
| 演示 BPMN | import by key | `shared/fixtures` |

正式契约见 `doc/sail/`；布局见 [指南-样例工程布局.md](../../../doc/helps/指南-样例工程布局.md)。
