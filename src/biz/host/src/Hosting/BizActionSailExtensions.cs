using System;
using sailflow.action.Hosting;
using sailflow.hosting;

namespace sailflow.biz.Hosting;

/// <summary>
/// 业务组合：启用 Action 扩展（IronPython）。
/// 脚本与 BPMN SQL 按流程定义执行；谁能保存流程定义由宿主授权。
/// </summary>
public static class BizActionSailExtensions
{
    /// <summary>
    /// 注册 Python Action/Script 处理器；之后仍可用 <c>AddActionMethod</c> / <c>AddScriptMethod</c> 扩展。
    /// </summary>
    public static ISailCollection UseBizAction(this ISailCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.UseIronPython();
    }

    public static SailClientBuilder UseBizAction(this SailClientBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.UseIronPython();
    }
}
