using sailflow.hosting;
using sailflow.hub.Hosting;
using sailflow.runtime.Hosting;

namespace sailflow.biz.Hosting;

/// <summary>产品门面：挂载 pure 默认扩展（LINQ Evaluator 适配器 / Guid 发号 / 内置 Action 方法）以及默认表达式能力体。</summary>
public static class BizRuntimeSailExtensions
{
    public static SailClientBuilder UseBizRuntimeDefaults(this SailClientBuilder builder)
        => BizExpressionsSailExtensions.UseBizExpressions(builder.UseSailRuntimeDefaults());

    public static ISailCollection UseBizRuntimeDefaults(this ISailCollection services)
        => BizExpressionsSailExtensions.UseBizExpressions(services.UseSailRuntimeDefaults());

    public static SailClient UseBizRuntimeDefaults(this SailClient client)
        => BizExpressionsSailExtensions.UseBizExpressions(client.UseSailRuntimeDefaults());
}
