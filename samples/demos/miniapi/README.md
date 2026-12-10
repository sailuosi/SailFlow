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

1. `SailClient` 挂载：`UseDatabase` + `UseBizAssignees` + `UseForm` + demo `IResourceService` + `UseSampleSchema`
2. 定义：保存 / 查询 BPMN、导入 `samples/shared/fixtures/demo-linear.bpmn`
3. 运行：`StartProcess` → 查待办 → `RunProcess`
4. 设计器：共用 [`samples/shared/designer-core`](../../shared/designer-core/README.md)；页面壳与 API 为本 demo 独占

非目标：完整 OA 办理条、菜单壳、门户推送、真实 MQ、组织相对算人。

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

## 冒烟（API）

```bash
curl -X POST http://localhost:5188/api/demo/schema/ensure
curl -X POST http://localhost:5188/api/demo/process/import-fixture
curl -X POST http://localhost:5188/api/demo/runtime/start \
  -H "Content-Type: application/json" \
  -d '{"processId":"b1e0e001-5eed-4000-8000-0000000000d1","assigneeUserId":"demo-alice","assigneeUserName":"Alice"}'
curl "http://localhost:5188/api/demo/runtime/tasks?userId=demo-alice"
# 再 POST /api/demo/runtime/run  { "taskId":"..." }
```

演示用户也可放请求头：`X-Demo-User` / `X-Demo-User-Name`。

## 边界

| 层 | 本 demo | 共用 |
|----|---------|------|
| 外层 API | `backend/Endpoints/` | 否 |
| 页面容器 | `frontend/` | 否 |
| 设计器核心 + 节点弹窗 | alias → `shared/designer-core` | 是 |
| 演示 BPMN | import fixture | `shared/fixtures` |

正式契约见 `doc/sail/`；布局见 [指南-样例工程布局.md](../../../doc/helps/指南-样例工程布局.md)。
