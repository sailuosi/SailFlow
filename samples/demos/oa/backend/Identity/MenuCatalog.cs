namespace sailflow.demo.oa.Identity;

public static class MenuCatalog
{
    public static object Build() => new
    {
        ok = true,
        groups = new object[]
        {
            new
            {
                key = "wf",
                title = "工作流程",
                children = new object[]
                {
                    new { path = "/wf/start", title = "发起中心", ready = true },
                    new { path = "/wf/mine", title = "我的流程", ready = true },
                    new { path = "/wf/todo", title = "我的待办", ready = true },
                    new { path = "/wf/done", title = "我的已办", ready = true },
                    new { path = "/wf/copyto", title = "抄送我的", ready = true },
                    new { path = "/wf/designer", title = "流程设计器", ready = true },
                    new { path = "/oa/timeoff", title = "请假查询", ready = true },
                    new { path = "/oa/timeoff/create", title = "请假申请", ready = true }
                }
            },
            new
            {
                key = "crm",
                title = "CRM 系统",
                children = new object[]
                {
                    new { path = "/crm", title = "CRM 概览", ready = true },
                    new { path = "/crm/lead", title = "线索", ready = true },
                    new { path = "/crm/account", title = "客户", ready = true },
                    new { path = "/crm/contact", title = "联系人", ready = true },
                    new { path = "/crm/opp", title = "商机", ready = true },
                    new { path = "/crm/deal", title = "合同", ready = true },
                    new { path = "/crm/receipt", title = "回款", ready = true }
                }
            },
            new
            {
                key = "erp",
                title = "ERP 系统",
                children = new object[]
                {
                    new { path = "/erp", title = "ERP 概览", ready = true },
                    new { path = "/erp/masters", title = "主数据", ready = true },
                    new { path = "/erp/po", title = "采购订单", ready = true },
                    new { path = "/erp/pin", title = "采购入库", ready = true },
                    new { path = "/erp/prt", title = "采购退货", ready = true },
                    new { path = "/erp/so", title = "销售订单", ready = true },
                    new { path = "/erp/sout", title = "销售出库", ready = true },
                    new { path = "/erp/srt", title = "销售退货", ready = true },
                    new { path = "/erp/xin", title = "其它入库", ready = true },
                    new { path = "/erp/xout", title = "其它出库", ready = true },
                    new { path = "/erp/xmove", title = "调拨", ready = true },
                    new { path = "/erp/xcheck", title = "盘点", ready = true },
                    new { path = "/erp/pay", title = "付款单", ready = true },
                    new { path = "/erp/collect", title = "收款单", ready = true }
                }
            }
        }
    };
}
