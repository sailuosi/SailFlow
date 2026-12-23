using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using sailflow.data;
using sailflow.service;

namespace SleveenAdmin.Sailflow.Biz.Hosting;

public static class FixtureBootstrap
{
    public static void ImportAll(IHostEnvironment env, IWorkflowService wf, OaBizHostOptions opts, ILogger? log = null)
    {
        ImportOne(env, wf, "timeoff.bpmn", opts.TimeOffProcessId, "请假审批", "TIMEOFF", log);
        ImportOne(env, wf, "crm-deal.bpmn", opts.CrmDealProcessId, "合同审批", "CRM_DEAL", log);
        ImportOne(env, wf, "crm-receipt.bpmn", opts.CrmReceiptProcessId, "回款审批", "CRM_RECEIPT", log);
        ImportOne(env, wf, "erp-bill.bpmn", opts.ErpBillProcessId, "ERP单据审批", "ERP_BILL", log);
        ImportOne(env, wf, "perm-request.bpmn", opts.PermRequestProcessId, "授权申请审批", "PERM_REQUEST", log);
    }

    public static bool ImportOne(
        IHostEnvironment env,
        IWorkflowService wf,
        string fileName,
        string processId,
        string processName,
        string processCode,
        ILogger? log = null)
    {
        var path = Resolve(env, fileName);
        if (path == null) return false;
        var xml = File.ReadAllText(path);
        var needSave = true;
        try
        {
            var existing = wf.GetProcessFile(processId, "1");
            needSave = existing == null || string.IsNullOrWhiteSpace(existing.XmlContent);
        }
        catch
        {
            needSave = true;
        }

        if (needSave)
        {
            try
            {
                var sameCode = wf.GetProcessList()
                    .FirstOrDefault(p =>
                        string.Equals(p.ProcessCode, processCode, StringComparison.OrdinalIgnoreCase)
                        && p.Deleted == 0);
                if (sameCode != null && !string.IsNullOrWhiteSpace(sameCode.XmlContent))
                    needSave = false;
            }
            catch
            {
                // 列表失败时仍按 ProcessId 判定
            }
        }

        if (!needSave) return true;

        wf.SaveProcessFile(new ProcessFileEntity
        {
            ProcessId = processId,
            ProcessName = processName,
            ProcessCode = processCode,
            Version = "1",
            Status = 1,
            XmlContent = xml
        });
        wf.UpdateProcessUsingState(processId, "1", 1);
        log?.LogInformation("oa biz fixture imported: {File} → {ProcessId}", fileName, processId);
        return true;
    }

    static string? Resolve(IHostEnvironment env, string fileName)
    {
        var candidates = new[]
        {
            Path.Combine(env.ContentRootPath, "samples", "bpmn", "demo", fileName),
            Path.Combine(AppContext.BaseDirectory, "samples", "bpmn", "demo", fileName),
            Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "..", "sailflow", "samples", "bpmn", "demo", fileName)),
            Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "sailflow", "samples", "bpmn", "demo", fileName))
        };
        return candidates.FirstOrDefault(File.Exists);
    }
}
