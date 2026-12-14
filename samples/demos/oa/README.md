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

## 数据库初始化（双轨）

| 轨 | 配置 | 自动入口 | 手动入口 |
|----|------|----------|----------|
| **应用侧**（system / portal / ebook / erp / crm / oa） | `Configuration/dbinit.json` → `DbInit` | 启动时若 `DbInit.Enabled=true` | Dev only：`POST /api/dev/dbinit` |
| **流程侧**（引擎 + 产品表 + FormBiz 薄表） | `Configuration/SailHost.json` → `Sail:Host` | `SailCash.EnsureSchemaOnce`（`InitSchema`） | `POST /api/sail/Probe/init-db?seed=` |
| **面板**（六域 + Probe，仅 Development） | — | — | `http://localhost:5000/dev/dbinit.html`（`GET /api/dev/dbinit/status`） |

域对象字段：`Enabled` / `Incremental`（缺列补齐） / `Seed` / `SeedUpdate`（默认 false：种子仅插入缺失行；true 才同步覆盖已有菜单等同 Id 行）。`Sa_Erp*` 只建在 master（erp 域），不进 sailflow 库。  
`Sail:Host:Seed=true` 时额外导入 OA BPMN fixture（`FixtureBootstrap`）。业务请求路径与 Health **不会**改表结构。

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


## 依赖

- `sailflow.biz` → 本仓 `src/biz/host`  
- `mooSQL.Ext` / `Hangfire.MooSql` → 仓外 sibling  
