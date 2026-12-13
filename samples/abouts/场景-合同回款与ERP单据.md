# 场景 · 合同 / 回款 / ERP（demos/oa）

> 旁白。对照：[demos/oa/规划.md](../demos/oa/规划.md) §3 · README：[demos/oa/README.md](../demos/oa/README.md)

## 共同模式：草稿再提交

合同、回款、ERP 单据均为 **先存草稿（0）→ Submit 置审批中（10）并 Start → 办理回写 20/30**。  
与请假「创建即启流」对照，便于讲两种 FormBiz 入口。

## CRM

| 步骤 | 操作 |
|------|------|
| 1 | Biz_ 页维护线索/客户；线索可转客户；公海 claim/release |
| 2 | **合同** 草稿 + 明细（savefull）→ `api/CrmForm/submit` → 待办同意 → `DocStatus=20` |
| 3 | **回款** 关联**已通过**合同 → 草稿 → 提交 → 办理 |
| 4 | 统计页看线索/客户/公海/合同各态 |

表：`Sa_Crm*`；FormCode：`CrmDeal` / `CrmReceipt`；CRUD：`/biz/sacrm*list`。

## ERP

短链路：订单→入库过账→付款。

| 步骤 | 操作 |
|------|------|
| 1 | **主数据**（分类/单位/产品/供应商/客户/仓/账户）走 Biz_ 页维护 |
| 2 | **采购订单**草稿 → 加明细 → 提交审批（`api/ErpForm/submit`） |
| 3 | 待办办理通过 → `DocStatus=20`；**入库**再提交，通过后 Kit 同事务 **库存+ / 流水 / 回写订单 InCount** |
| 4 | **付款**关联入库金额，通过后回写 `PaidAmount`（超额禁止） |
| 5 | 结存/流水只读页；首页卡片薄汇总 |

表：`Sa_Erp*` 分表头行；CRUD：`/biz/saerp*list`；FormCode：`ErpPo`…`ErpCollect`；流程共用 `erp-bill.bpmn`。  
弃用统一 `erp_bill` 薄栈。红线：无「只改审核标志、不启流」按钮。

## 设计器

Sail 设计器可切换请假 / 合同 / 回款 / ERP 四条种子定义；Save 写回引擎库。  
