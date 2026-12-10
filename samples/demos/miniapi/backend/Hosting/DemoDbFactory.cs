using Microsoft.Extensions.Options;
using mooSQL.config;
using mooSQL.data;

namespace sailflow.demo.miniapi.Hosting;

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
}

/// <summary>极简 mooSQL 连接池：demo 自建，不依赖产品 Host 的 DBCash。</summary>
public sealed class DemoDbFactory
{
    readonly DBInsCash _cash;
    readonly int _position;

    public DemoDbFactory(IConfiguration configuration, IHostEnvironment env, IOptions<DemoHostOptions> hostOpts)
    {
        var section = configuration.GetSection(DemoDbOptions.SectionName);
        var positions = section.GetSection("Connections").Get<List<DBPosition>>()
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
