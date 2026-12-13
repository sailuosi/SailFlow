using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using sailflow.result;
using SleveenAdmin.Foundation.Access;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Foundation.Options;
using SleveenAdmin.Sailflow.FormBiz;

namespace SleveenAdmin.Sailflow.Biz.PermRequest;

[Scoped]
public sealed class PermRequestStarter(
    PermRequestService store,
    SailFormBizHost bizHost,
    IOptions<OaAccessOptions> options,
    ILogger<PermRequestStarter> logger) : IOaPermRequestStarter
{
    const string DefaultProcessId = "perm-request";

    public Guid StartForConstraint(
        string applicantId,
        string applicantName,
        string initiatorId,
        string targetKind,
        string? targetCode,
        Guid? targetId,
        string ruleCode,
        string reason)
    {
        if (!options.Value.PermissionRequestEnabled)
            throw new InvalidOperationException("授权申请未启用");

        if (store.HasPending(applicantId, targetKind, targetCode, targetId))
            throw new InvalidOperationException("同一目标已有待审批申请");

        // 同步阻塞启流：调用方在 HTTP 请求线程
        var task = bizHost.SubmitAndStartAsync(new SubmitBizFormRequest
        {
            FormCode = PermRequestStatus.FormCode,
            ProcessId = DefaultProcessId,
            Version = "1",
            UserId = initiatorId,
            UserName = initiatorId,
            PayloadJson = JsonSerializer.Serialize(new
            {
                applicantId,
                applicantName,
                targetKind,
                targetCode,
                targetId,
                reason,
                constraintRuleCode = ruleCode
            })
        });
        var (ctx, exec) = task.GetAwaiter().GetResult();
        if (!string.IsNullOrWhiteSpace(ctx.Error))
            throw new InvalidOperationException(ctx.Error);
        if (exec == null || exec.Status != WfExecutedStatus.Success)
            throw new InvalidOperationException(exec?.Message ?? "启流失败");

        logger.LogInformation("Constraint RequireApproval started PermRequest {BizPk} rule={Rule}", ctx.BizPK, ruleCode);
        return Guid.TryParse(ctx.BizPK, out var id) ? id : Guid.Empty;
    }
}
