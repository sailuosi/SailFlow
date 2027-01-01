# demos/oa · OA 业务宿主（sleveen-oa）

> 状态：**去 Demo 命名 · 业务面按规划补齐**（2026-12-12）  
> 规划：[规划.md](./规划.md)

## 定位

Admin 全功能壳 + 工作流审批中心 + **完整 CRM / ERP / 请假**（FormBiz）。  
业务标识**不带** `Demo` / `demo_`；目录名 `demos/oa` 仅表示样例宿主位置。

## 运行

```bash
dotnet run --project samples/demos/oa/backend/core/SleveenAdmin.Web.Api/SleveenAdmin.Web.Api.csproj
cd samples/demos/oa/web && npm install && npm run dev
```

默认前端端口以 sleveen-oa 配置为准（常见 `9527`）。解决方案：`backend/sleveen-oa.sln`。表名变更后请重建/清空示例库。

## 业务 API（无 Demo 前缀）

| API | FormCode | 表 |
|-----|----------|-----|
| `/api/TimeOff/*` | `TimeOff` | `oa_timeoff` |
| `/biz/sacrm*list/*` · `/api/CrmForm/submit` | `CrmDeal` / `CrmReceipt` | `Sa_Crm*`（Biz_ + FormBiz） |
| `/biz/saerp*list/*` · `/api/ErpForm/submit` | `ErpPo`…`ErpCollect` | `Sa_Erp*`（Biz_ CRUD + FormBiz） |

配置节：`OaBiz`（`Configuration/OaBiz.json`）。种子 BPMN：`backend/sailflow/samples/bpmn/demo/*.bpmn`。

## 数据库初始化（手动优先）

**唯一推荐入口（Development）**：`/dev/dbinit.html` → `POST /api/dev/dbinit`。

| 项 | 说明 |
|----|------|
| 七域 | `system` · `portal` · `ebook` · `erp` · `crm` · `oa` · **`sail`** |
| 配置 | `Configuration/dbinit.json` → `DbInit`；仓库默认 **`Enabled=false`**、各域 **`Enabled=false`** |
| 启动自动 | 仅当本机把 `DbInit.Enabled=true` 且域 `Enabled=true` 时，`AppDbInitOrchestrator.RunAutoAsync` 才跑 |
| 流程表 | 点管理页 **sail** 卡（`SailDbDomainInitializer`）；`Sail:Host:InitSchema` 仓库默认 **false** |
| 兼容 | `POST /api/sail/Probe/init-db` 仅 Development；日常用 sail 卡 |
| 禁令 | 业务请求路径禁止 `EnsureTable` / 旁路 DDL；缺表提示指向 `/dev/dbinit.html` |

域字段：`Incremental`（缺列补齐） / `Seed` / `SeedUpdate`（默认 false：仅插缺失行）。`Sa_Erp*` 只建在 master（erp 域），不进 sailflow 库。sail 域 `Seed=true` 时含产品种子 + OA BPMN fixture。

宿主运转时间走本地时钟。旧库从 UTC 切过来时，按 [clock-local.md](./doc/clock-local.md) 手工平移，不要在启动或请求路径自动改库。

## 菜单与路由

| 域 | 路径 | 能力 |
|----|------|------|
| 请假 | `/oa/timeoff` · `/create` · `/detail` | 创建即启流；办理壳 `Biz_Sa_TimeOffHandle` |
| CRM | `/crm/lead|account|pool|contact|opp|deal|receipt|plan|sku|follow|stats` | Biz_ 漏斗/公海；合同/回款草稿提交；统计卡片 |
| ERP | `/erp/home` · `/erp/product|purchase|sale|stock|finance/*` | Biz_ 主数据/分表单据；订单→入库过账→付款；结存流水 |

旧 `SailLeave` / `/sail/leave` 保留兼容（菜单默认隐藏）。

## 验收路径

1. 请假：列表 → 新建并启流 → 待办办理 → 通过后 `doc_status=20`  
2. 合同：草稿 → 加明细 → 提交 → 办理壳见合同摘要  
3. 回款：关联合同草稿 → 提交  
4. 公海：客户投入公海 → 公海领取  
5. ERP：主数据增删 → 采购订单草稿 → 提交审批 → 入库过账(库存+) → 付款回写  
6. 消息中心：先在 `/dev/dbinit.html` 对 **system** 域做增量补列（`SysNotice` 的 `Sn_Category` / `Sn_Link` / `Sn_SourceKey`）。甲登录发起请假；乙保持登录无需刷新，顶栏铃铛出现未读角标并弹出右下角 Toast；点 Toast 或铃铛进入办理壳。抄送、批示 @提及、管理端发布公告/站内信同样进入 `/p1/notice-inbox`，并可「全部已读」。Hub 地址 `/hubs/message`；连不上时约 30 秒轮询未读数。


## 依赖

- `sailflow.biz` → 本地包 **1.0.7-bizfacade.1**（仓库根 `release/`；`backend/nuget.config`）  
- 开发期 `mooSQL.Ext` / `Hangfire.MooSql` → 仓外 sibling；发布 twin 仍走对应 NuGet  
