using Microsoft.Extensions.DependencyInjection;
using sailflow.biz.Approval;
using sailflow.biz.Hosting;
using sailflow.hosting;
using SleveenAdmin.Foundation.Access;
using SleveenAdmin.Sailflow.Biz.Crm;
using SleveenAdmin.Sailflow.Biz.Erp;
using SleveenAdmin.Sailflow.Biz.PermRequest;
using SleveenAdmin.Sailflow.Biz.TimeOff;
using SleveenAdmin.Sailflow.FormBiz.Handlers;
using SleveenAdmin.Sailflow.Service;

namespace SleveenAdmin.Sailflow.FormBiz;

public static class SailFormBizHostingExtensions
{
    /// <summary>DI：Registry + OA 业务/Leave/Dynamic Handler + Host 模板。</summary>
    public static IServiceCollection AddSailFormBiz(this IServiceCollection services)
    {
        services.AddScoped<ErpDocStore>();
        services.AddScoped<ErpStockPosting>();
        services.AddScoped<CrmSaDocStore>();
        services.AddScoped<TimeOffService>();
        services.AddScoped<PermRequestService>();

        services.AddScoped<ISailFormBizHandler, TimeOffApproval>();
        services.AddScoped<ISailFormBizHandler, PermRequestApproval>();
        services.AddScoped<IOaPermRequestStarter, PermRequestStarter>();
        services.AddScoped<ISailFormBizHandler, CrmDealApproval>();
        services.AddScoped<ISailFormBizHandler, CrmReceiptApproval>();

        services.AddScoped<ISailFormBizHandler, ErpPoApproval>();
        services.AddScoped<ISailFormBizHandler, ErpPinApproval>();
        services.AddScoped<ISailFormBizHandler, ErpPrApproval>();
        services.AddScoped<ISailFormBizHandler, ErpSoApproval>();
        services.AddScoped<ISailFormBizHandler, ErpSoutApproval>();
        services.AddScoped<ISailFormBizHandler, ErpSrApproval>();
        services.AddScoped<ISailFormBizHandler, ErpMoveApproval>();
        services.AddScoped<ISailFormBizHandler, ErpCheckApproval>();
        services.AddScoped<ISailFormBizHandler, ErpPayApproval>();
        services.AddScoped<ISailFormBizHandler, ErpCollectApproval>();
        services.AddScoped<ISailFormBizHandler, ErpXinApproval>();
        services.AddScoped<ISailFormBizHandler, ErpXoutApproval>();

        // 兼容旧 WfLeaveController / SailLeavePage（后续可删）
        services.AddScoped<ISailFormBizHandler, LeaveFormBizHandler>();
        services.AddScoped<ISailFormBizHandler, DynamicFormBizHandler>();
        services.AddScoped<SailFormBizRegistry>();
        services.AddScoped<SailFormBizHost>();
        return services;
    }

    public static SailClientBuilder UseFormBizLifecycleHook(this SailClientBuilder builder)
        => builder.UseApprovalBusinessForHostFormBiz();

    /// <summary>显式挂载：OA 业务 + 请假兼容 + Dynamic → UseApprovalBusiness（默认 Match=All）。</summary>
    public static SailClientBuilder UseApprovalBusinessForHostFormBiz(this SailClientBuilder builder)
        => builder.UseApprovalBusinessForHostFormBiz(configure: null);

    /// <summary>同上，并透传 <see cref="ApprovalBusinessOptions"/>（Match / ProcessCodes 等）。</summary>
    public static SailClientBuilder UseApprovalBusinessForHostFormBiz(
        this SailClientBuilder builder,
        Action<ApprovalBusinessOptions>? configure)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddApprovalBusiness(c => new TimeOffApproval(new TimeOffService(c)));
        builder.AddApprovalBusiness(c => new PermRequestApproval(new PermRequestService(c)));
        builder.AddApprovalBusiness(_ => new CrmDealApproval(new CrmSaDocStore()));
        builder.AddApprovalBusiness(_ => new CrmReceiptApproval(new CrmSaDocStore()));
        builder.AddApprovalBusiness(c => ErpHandlers.Po(c));
        builder.AddApprovalBusiness(c => ErpHandlers.Pin(c));
        builder.AddApprovalBusiness(c => ErpHandlers.Pr(c));
        builder.AddApprovalBusiness(c => ErpHandlers.So(c));
        builder.AddApprovalBusiness(c => ErpHandlers.Sout(c));
        builder.AddApprovalBusiness(c => ErpHandlers.Sr(c));
        builder.AddApprovalBusiness(c => ErpHandlers.Move(c));
        builder.AddApprovalBusiness(c => ErpHandlers.Check(c));
        builder.AddApprovalBusiness(c => ErpHandlers.Pay(c));
        builder.AddApprovalBusiness(c => ErpHandlers.Collect(c));
        builder.AddApprovalBusiness(c => ErpHandlers.Xin(c));
        builder.AddApprovalBusiness(c => ErpHandlers.Xout(c));

        builder.AddApprovalBusiness(c => new LeaveFormBizHandler(new SailLeaveService(c)));
        builder.AddApprovalBusiness(_ => new DynamicFormBizHandler());
        return builder.UseApprovalBusiness(configure);
    }
}
