using Microsoft.Extensions.Options;
using mooSQL.config;
using mooSQL.data;

namespace sailflow.demo.oa.Hosting;

public sealed class DemoDbOptions
{
    public const string SectionName = "DBCoonfig";
    public List<DBPosition> Connections { get; set; } = new();
}

public sealed class DemoHostOptions
{
    public const string SectionName = "Demo";
    public int DbPosition { get; set; }
    public string DefaultUserId { get; set; } = "demo-alice";
    public string DefaultUserName { get; set; } = "Alice";
    /// <summary>请假种子流程 ProcessId（与 fixtures/timeoff.bpmn 对齐）。</summary>
    public string TimeOffProcessId { get; set; } = "c2f1e001-7eed-4000-8000-0000000000a1";
    public string CrmDealProcessId { get; set; } = "d3f2e001-7eed-4000-8000-0000000000b1";
    public string CrmReceiptProcessId { get; set; } = "d3f2e001-7eed-4000-8000-0000000000b2";
    /// <summary>ERP 各单据共用一条审批定义（FormCode 仍按 kind 区分）。</summary>
    public string ErpBillProcessId { get; set; } = "e4f3e001-7eed-4000-8000-0000000000c1";
}

public sealed class OaDbFactory
{
    readonly DBInsCash _cash;
    readonly int _position;

    public OaDbFactory(IConfiguration configuration, IHostEnvironment env, IOptions<DemoHostOptions> hostOpts)
    {
        var positions = configuration.GetSection(DemoDbOptions.SectionName)
                            .GetSection("Connections").Get<List<DBPosition>>()
                        ?? new List<DBPosition>();
        if (positions.Count == 0)
            throw new InvalidOperationException("DBCoonfig:Connections 不能为空。");

        foreach (var pos in positions)
        {
            if (string.Equals(pos.DbType, "SQLITE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(pos.DbType, "SQLite", StringComparison.OrdinalIgnoreCase))
            {
                pos.ConnectString = EnsureSqlitePath(pos.ConnectString, env.ContentRootPath);
            }
        }

        _cash = new DBClientBuilder()
            .useDataBase(positions)
            .doBuild();
        _position = hostOpts.Value.DbPosition;
    }

    public DBInstance GetDb() => _cash.getInstance(_position);

    static string EnsureSqlitePath(string? connectString, string contentRoot)
    {
        if (string.IsNullOrWhiteSpace(connectString))
            return connectString ?? string.Empty;

        const string prefix = "Data Source=";
        var parts = connectString.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var rebuilt = new List<string>(parts.Length);

        foreach (var part in parts)
        {
            if (!part.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                rebuilt.Add(part);
                continue;
            }

            var dataSource = part[prefix.Length..].Trim().Trim('"');
            if (string.IsNullOrEmpty(dataSource)
                || dataSource.Equals(":memory:", StringComparison.OrdinalIgnoreCase)
                || Path.IsPathRooted(dataSource))
            {
                if (Path.IsPathRooted(dataSource))
                {
                    var parent = Path.GetDirectoryName(dataSource);
                    if (!string.IsNullOrEmpty(parent))
                        Directory.CreateDirectory(parent);
                }

                rebuilt.Add(part);
                continue;
            }

            var absolute = Path.GetFullPath(Path.Combine(contentRoot, dataSource));
            var dir = Path.GetDirectoryName(absolute);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            rebuilt.Add(prefix + absolute);
        }

        return string.Join(';', rebuilt);
    }
}
