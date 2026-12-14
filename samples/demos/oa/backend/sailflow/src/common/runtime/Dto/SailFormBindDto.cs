namespace SleveenAdmin.Sailflow.Dto;

/// <summary>流程元数据 form_bind_json 根对象（含端切片 clients）。</summary>
public class SailFormBindDto
{
    public string? ViewType { get; set; }
    public string? View { get; set; }
    public Dictionary<string, object?>? Params { get; set; }
    /// <summary>端键 → 覆盖切片（default/pc/app/pad）。</summary>
    public Dictionary<string, SailFormBindDto>? Clients { get; set; }
    /// <summary>节点编码 → 覆盖（可再含 clients）。</summary>
    public Dictionary<string, SailFormBindDto>? Nodes { get; set; }
}

/// <summary>办理详情解析后的表单绑定（含注册表兜底）。</summary>
public class ResolvedFormBindDto
{
    public string Client { get; set; } = "pc";
    public string ViewType { get; set; } = "component";
    public string View { get; set; } = "";
    public Dictionary<string, object?> Params { get; set; } = new();

    /// <summary>业务办理表单主键 prop 名（如 timeOffId / dealId）；前端 v-bind 用。</summary>
    public string? BizPkProp { get; set; }

    /// <summary>可编辑 prop 名（如 editable）；可空。</summary>
    public string? EditableProp { get; set; }

    /// <summary>命中的节点编码（有节点覆盖时）。</summary>
    public string? ActivityKey { get; set; }

    /// <summary>release | meta | registry | viewPath | none（可带 +node / +client 后缀）。</summary>
    public string Source { get; set; } = "none";
}
