namespace SleveenAdmin.Sailflow.Biz.Hosting;

/// <summary>demos/oa 业务种子流程 ProcessId（与 samples/bpmn/demo/*.bpmn 对齐）。</summary>
public sealed class OaBizHostOptions
{
    public const string SectionName = "OaBiz";

    public string TimeOffProcessId { get; set; } = "c2f1e001-7eed-4000-8000-0000000000a1";
    public string CrmDealProcessId { get; set; } = "d3f2e001-7eed-4000-8000-0000000000b1";
    public string CrmReceiptProcessId { get; set; } = "d3f2e001-7eed-4000-8000-0000000000b2";
    public string ErpBillProcessId { get; set; } = "e4f3e001-7eed-4000-8000-0000000000c1";
    public string PermRequestProcessId { get; set; } = "perm-request";
}
