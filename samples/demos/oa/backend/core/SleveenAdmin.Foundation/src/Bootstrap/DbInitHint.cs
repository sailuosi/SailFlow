namespace SleveenAdmin.Foundation.Bootstrap;

/// <summary>缺表/缺列时的统一提示（禁止业务路径旁路建表）。</summary>
public static class DbInitHint
{
    public const string PagePath = "/dev/dbinit.html";

    public static string ForDomain(string domainKey) =>
        $"库表未就绪，请到 {PagePath} 执行「{domainKey}」域后再试。";

    public static InvalidOperationException ExceptionForDomain(string domainKey) =>
        new(ForDomain(domainKey));
}
