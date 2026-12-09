using System.Collections.Generic;

namespace sailflow.xml
{
    /// <summary>
    /// 流程级批示墙配置（对应 <c>sf:opinionWall</c>）。
    /// 流程模型转换时挂入 <see cref="Process.OpinionWall"/>；落轨据此带 GroupKey。
    /// </summary>
    public class OpinionWallDefinition
    {
        /// <summary>
        /// 获取或设置 Enable。
        /// </summary>
        public bool Enable { get; set; }

        /// <summary>排序方式：TimeAsc / TimeDesc / GroupOrderThenTimeAsc</summary>
        public string SortMode { get; set; }

        /// <summary>
        /// 获取或设置 Groups。
        /// </summary>
        public IList<OpinionGroupDefinition> Groups { get; set; } = new List<OpinionGroupDefinition>();

        /// <summary>有效开启 = enable ∧ 至少一组。</summary>
        public bool IsEffectivelyEnabled =>
            Enable && Groups != null && Groups.Count > 0;
    }

    /// <summary>批示墙分组定义（一组展示区）。</summary>
    public class OpinionGroupDefinition
    {
        /// <summary>分组键（节点策略 GroupKey 对齐）。</summary>
        public string Key { get; set; }
        /// <summary>分组标题。</summary>
        public string Title { get; set; }
        /// <summary>排序权重。</summary>
        public int Sort { get; set; }

        /// <summary>前端分组区高度 CSS（如 <c>170px</c>）；空=自适应。</summary>
        public string Height { get; set; }
    }

    /// <summary>节点级批示策略（对应 <c>sf:opinionPolicy</c>）。</summary>
    public class OpinionPolicyDefinition
    {
        /// <summary>
        /// 获取或设置 GroupKey。
        /// </summary>
        public string GroupKey { get; set; }
        /// <summary>
        /// 获取或设置 AllowReply。
        /// </summary>
        public bool AllowReply { get; set; }
        /// <summary>
        /// 获取或设置 AllowAttachment。
        /// </summary>
        public bool AllowAttachment { get; set; }
        /// <summary>
        /// 获取或设置 RequireAuth。
        /// </summary>
        public bool RequireAuth { get; set; }
        /// <summary>
        /// 获取或设置 SameUserMode。
        /// </summary>
        public string SameUserMode { get; set; } = "ShowAll";
        /// <summary>
        /// 获取或设置 SortMode。
        /// </summary>
        public string SortMode { get; set; }
        /// <summary>
        /// 获取或设置 DefaultComment。
        /// </summary>
        public string DefaultComment { get; set; }
        /// <summary>
        /// 获取或设置 ShowAttitude。
        /// </summary>
        public bool ShowAttitude { get; set; } = true;
        /// <summary>
        /// 获取或设置 SignFields。
        /// </summary>
        public string SignFields { get; set; } = "name,date,time";
        /// <summary>
        /// 批示墙上显示哪些动词轨迹（逗号分隔 VerbId；含 <c>Opinion</c> 表示纯批示）。
        /// 引擎落轨不消费；前端过滤用。空=全部显示。
        /// </summary>
        public string WallVerbs { get; set; }
        /// <summary>Custom（缺省）或 Vote（固定 Yes/No/None，禁 bindVerb）。</summary>
        public string AttitudeModel { get; set; }
        /// <summary>
        /// 获取或设置 Attitudes。
        /// </summary>
        public IList<OpinionAttitudeDefinition> Attitudes { get; set; } = new List<OpinionAttitudeDefinition>();
    }

    /// <summary>批示态度项（同意/拒绝等）；可绑定办理动词并驱动席位效果。</summary>
    public class OpinionAttitudeDefinition
    {
        /// <summary>态度编码。</summary>
        public string Code { get; set; }
        /// <summary>展示文案。</summary>
        public string Label { get; set; }
        /// <summary>绑定的办理动词 Id；空则不绑定。</summary>
        public string BindVerb { get; set; }
        /// <summary>条件上下文键；缺省 <c>opinionAttitude</c>。</summary>
        public string VarKey { get; set; } = "opinionAttitude";
        /// <summary>点选该态度时自动填入的默认意见正文；空=不联动。</summary>
        public string DefaultComment { get; set; }
        /// <summary>办结写席：Agreed / Refused / Abstain；空则按 code 约定或默认 Agreed。</summary>
        public string SeatEffect { get; set; }
    }
}
