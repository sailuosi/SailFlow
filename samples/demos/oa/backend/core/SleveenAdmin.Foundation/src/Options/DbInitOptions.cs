namespace SleveenAdmin.Foundation.Options;

/// <summary>应用侧库表初始化（配置节 <c>DbInit</c>）。流程库不在此节，见 <c>Sail:Host</c>。</summary>
public sealed class DbInitOptions
{
    public const string SectionName = "DbInit";

    /// <summary>启动后是否自动跑编排器。Dev 手动 API 不受此开关限制。</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>业务/宿主域；key 大小写不敏感：system / portal / ebook / erp / crm / oa。</summary>
    public Dictionary<string, DbInitDomainOptions> Domains { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>单个业务域的建表/种子开关。</summary>
public sealed class DbInitDomainOptions
{
    public bool Enabled { get; set; } = true;

    /// <summary>true：缺表创建、缺列补齐；false：仅建缺失表，不改已有表结构。</summary>
    public bool Incremental { get; set; } = true;

    /// <summary>是否写入该域种子；无种子实现的域忽略。</summary>
    public bool Seed { get; set; }

    /// <summary>
    /// 种子写入策略：false（默认）仅插入不存在的行；true 时对已存在同 Id 种子行做字段同步更新（如菜单）。
    /// </summary>
    public bool SeedUpdate { get; set; }
}

/// <summary>手动/编排一次运行时的覆盖参数。</summary>
public sealed class DbInitRunRequest
{
    /// <summary>仅跑这些域；空或 null 表示配置中 Enabled 的全部域。</summary>
    public string[]? Domains { get; set; }

    /// <summary>覆盖各域 Incremental；null 用配置。</summary>
    public bool? Incremental { get; set; }

    /// <summary>覆盖各域 Seed；null 用配置。</summary>
    public bool? Seed { get; set; }

    /// <summary>覆盖各域 SeedUpdate；null 用配置（默认 false = 仅插入）。</summary>
    public bool? SeedUpdate { get; set; }

    /// <summary>忽略进程内 once 标记，强制再跑。</summary>
    public bool Force { get; set; }
}
