# demos/oa · OA 示例宿主

> 状态：**W0–W3 可运行**（2026-12-12）  
> 规划：[规划.md](./规划.md) · 盘点：[调研-deep-office业务模块.md](./调研-deep-office业务模块.md)

## 定位

薄 Admin 壳 + **工作流 / CRM / ERP**（菜单锚点锁定）。  
已交付：**W0–W3** + 设计器（`shared/designer-core`）+ [abouts 旁白](../../abouts/README.md)。

## 运行

```bash
dotnet run --project samples/demos/oa/backend/sailflow.demo.oa.csproj
# http://localhost:5190

cd samples/demos/oa/frontend && npm install && npm run dev
# http://localhost:5179
```

演示用户：`demo-alice` / `demo-bob` / `demo-carol` / `demo-dave`。

## 演示路径

**请假（创建即启流）**  
Alice 请假 → 指定 Bob → Bob 待办同意 → 列表 `doc_status=20`

**合同（草稿再提交）**  
Alice 建客户 → 合同草稿 → 提交给 Bob → Bob 同意 → `doc_status=20`

**回款**  
选已通过合同 → 回款草稿 → 提交审批 → 办理回写

**ERP（草稿再提交）**  
主数据种子 → 采购订单草稿 → 提交给 Bob → Bob 同意 → `doc_status=20`  
（12 类单据共用 `erp-bill.bpmn`，FormCode 按 kind 区分）

**审批中心**  
发起中心 · 我的流程 · 待办/已办 · 抄送我的（办理页可抄送，不产生待办）

**设计器**  
菜单「流程设计器」→ 切换请假/合同/回款/ERP 定义 → 编辑保存

走读脚本见 [`samples/abouts/`](../../abouts/README.md)。

## 表 / FormCode（自定）

| 业务 | 表 | FormCode |
|------|-----|----------|
| 请假 | `demo_timeoff` | `DemoTimeOff` |
| 合同 | `demo_crm_deal` | `DemoCrmDeal` |
| 回款 | `demo_crm_receipt` | `DemoCrmReceipt` |
| 线索/客户/联系人/商机 | `demo_crm_*` | 无流程 |
| ERP 主数据 | `demo_erp_vendor` 等 | 无流程 |
| ERP 单据 | `demo_erp_bill`（`bill_kind`） | `DemoErpPo` … `DemoErpCollect`（12 个） |

## 红线

- 不照搬 deep-office 表名/Key  
- NuGet `sailflow.biz`  
- ERP 禁止一键审核、只改状态不启流  
