using SleveenAdmin.Foundation.Options;

namespace SleveenAdmin.System.Bootstrap;

public interface IDbInitializer
{
    Task InitializeAsync(DbInitDomainOptions options, CancellationToken cancellationToken = default);
}
