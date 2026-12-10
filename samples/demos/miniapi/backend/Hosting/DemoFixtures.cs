namespace sailflow.demo.miniapi.Hosting;

/// <summary>
/// 来自宿主 sleveen-admin/backend/sailflow/samples 的演示 BPMN 目录。
/// ProcessId 与宿主种子对齐（若有）；其余分配稳定 DEMO Guid。
/// </summary>
public static class DemoFixtures
{
    public sealed record FixtureItem(
        string Key,
        string Group,
        string Title,
        string RelativePath,
        string ProcessId,
        string? DependsOnKey = null);

    public static readonly IReadOnlyList<FixtureItem> All =
    [
        new("demo-linear", "basic", "线性审批（demo）", "demo-linear.bpmn",
            "b1e0e001-5eed-4000-8000-0000000000d1"),
        new("demoflow", "basic", "演示流程（宿主 seed）", "seed/demoflow.bpmn",
            "d334770c-0fae-4a04-9030-a41bccbc3d23"),
        new("sequence", "logic", "顺序", "logic/sequence.bpmn",
            "b1e0e001-5eed-4000-8000-000000000101"),
        new("gateway", "logic", "并行网关", "logic/gateway.bpmn",
            "b1e0e001-5eed-4000-8000-000000000102"),
        new("multipleinstance", "logic", "多实例", "logic/multipleinstance.bpmn",
            "b1e0e001-5eed-4000-8000-000000000103"),
        new("andsplitmi", "logic", "并行多实例", "logic/andsplitmi.bpmn",
            "b1e0e001-5eed-4000-8000-000000000104"),
        new("subprocess", "logic", "子流程", "logic/subprocess.bpmn",
            "b1e0e001-5eed-4000-8000-000000000105"),
        new("complex", "logic", "综合（旧）", "logic/complex.bpmn",
            "b1e0e001-5eed-4000-8000-000000000106"),
        new("complexcond", "logic", "复杂条件网关", "logic/complexcond.bpmn",
            "a0e0e001-5eed-4000-8000-000000000021"),
        new("nestedsub", "logic", "嵌套子流程", "logic/nestedsub.bpmn",
            "a0e0e001-5eed-4000-8000-000000000022"),
        new("refsubchild", "logic", "引用子流程-子件", "logic/refsubchild.bpmn",
            "a0e0e001-5eed-4000-8000-000000000023"),
        new("refsubparent", "logic", "引用子流程-父流程", "logic/refsubparent.bpmn",
            "a0e0e001-5eed-4000-8000-000000000024", DependsOnKey: "refsubchild"),
        new("complexroute", "logic", "综合复杂路由", "logic/complexroute.bpmn",
            "a0e0e001-5eed-4000-8000-000000000025"),
        new("askforleave", "business", "请假", "business/askforleave.bpmn",
            "b1e0e001-5eed-4000-8000-000000000201"),
        new("contract", "business", "合同", "business/contract.bpmn",
            "b1e0e001-5eed-4000-8000-000000000202"),
        new("eorder", "business", "电子订单", "business/eorder.bpmn",
            "b1e0e001-5eed-4000-8000-000000000203"),
        new("officein", "business", "办公用品入库", "business/officein.bpmn",
            "b1e0e001-5eed-4000-8000-000000000204"),
        new("reimbursement", "business", "报销", "business/reimbursement.bpmn",
            "b1e0e001-5eed-4000-8000-000000000205"),
        new("warehousing", "business", "仓储", "business/warehousing.bpmn",
            "b1e0e001-5eed-4000-8000-000000000206"),
    ];

    public static FixtureItem? Find(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        return All.FirstOrDefault(x => string.Equals(x.Key, key.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public static string? ResolveFixturesRoot(IHostEnvironment env)
    {
        var candidates = new[]
        {
            Path.Combine(env.ContentRootPath, "fixtures"),
            Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "..", "..", "shared", "fixtures")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "fixtures")),
        };
        return candidates.FirstOrDefault(Directory.Exists);
    }

    public static string? ResolveFile(IHostEnvironment env, FixtureItem item)
    {
        var root = ResolveFixturesRoot(env);
        if (root == null) return null;
        var path = Path.GetFullPath(Path.Combine(root, item.RelativePath));
        return File.Exists(path) ? path : null;
    }
}
