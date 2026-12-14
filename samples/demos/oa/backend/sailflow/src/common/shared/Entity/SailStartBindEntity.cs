using mooSQL.data;

namespace SleveenAdmin.Sailflow.Entity;

/// <summary>
/// 业务侧发起绑定边：业务键 → 可启动流程（配置端；不驱动门户）。
/// </summary>
[SooTable(Name = "sf_start_bind", Caption = "业务发起绑定", Type = DBTableType.Table)]
public class SailStartBindEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id", Caption = "主键")]
    public Guid? Id { get; set; }

    /// <summary>业务键（FormCode / BizChannel，如 CrmDeal）。</summary>
    [SooColumn(Name = "biz_key", Length = 64, Caption = "业务键")]
    public string BizKey { get; set; } = "";

    /// <summary>流程键：ProcessCode（稳定）；启流时解析 ProcessId+Version。</summary>
    [SooColumn(Name = "process_key", Length = 128, Caption = "流程键ProcessCode")]
    public string ProcessKey { get; set; } = "";

    /// <summary>排序号，升序；越小越优先。</summary>
    [SooColumn(Name = "sort_no", Caption = "排序号")]
    public int SortNo { get; set; }

    /// <summary>组织外键；空字符串=不限组织（公共边）。</summary>
    [SooColumn(Name = "org_id", Length = 64, Caption = "组织外键")]
    public string OrgId { get; set; } = "";

    /// <summary>动态条件 URL 查询串 a=1&amp;b=2；空=无条件。</summary>
    [SooColumn(Name = "match_query", Length = 1000, Caption = "匹配条件查询串")]
    public string MatchQuery { get; set; } = "";

    /// <summary>流程别名（单选展示；空则用流程名）。</summary>
    [SooColumn(Name = "alias", Length = 128, Caption = "流程别名")]
    public string Alias { get; set; } = "";

    /// <summary>1=启用；0=停用。</summary>
    [SooColumn(Name = "enabled", Caption = "是否启用")]
    public int Enabled { get; set; } = 1;

    /// <summary>默认启动参数 URL 查询串；并入 Start Conditions。</summary>
    [SooColumn(Name = "default_start_params", Length = 2000, Caption = "默认启动参数")]
    public string DefaultStartParams { get; set; } = "";

    /// <summary>短提示。</summary>
    [SooColumn(Name = "tip", Length = 500, Caption = "提示")]
    public string Tip { get; set; } = "";

    /// <summary>说明。</summary>
    [SooColumn(Name = "description", DataType = DataFam.Text, Tag = "sail.text", Caption = "说明")]
    public string Description { get; set; } = "";

    /// <summary>备注。</summary>
    [SooColumn(Name = "remark", Length = 500, Caption = "备注")]
    public string Remark { get; set; } = "";

    [SooColumn(Name = "updated_at", Caption = "更新时间")]
    public DateTime? UpdatedAt { get; set; }
}
