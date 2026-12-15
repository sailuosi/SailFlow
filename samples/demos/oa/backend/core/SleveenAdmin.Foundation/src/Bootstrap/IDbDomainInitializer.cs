using SleveenAdmin.Foundation.Options;

namespace SleveenAdmin.Foundation.Bootstrap;

/// <summary>分域库表初始化适配器。</summary>
public interface IDbDomainInitializer
{
    string Key { get; }

    /// <summary>执行建表/种子，返回日志文本。</summary>
    Task<string> InitializeAsync(DbInitDomainOptions options, CancellationToken cancellationToken = default);
}
