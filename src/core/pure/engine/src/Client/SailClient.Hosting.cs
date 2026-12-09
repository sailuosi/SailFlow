using sailflow.hosting;

namespace sailflow.hosting;

public partial class SailClient
{
    /// <summary>创建宿主建造器（Build 前可 <c>UseXxx</c>）。</summary>
    public static SailClientBuilder CreateBuilder() => new();
}
