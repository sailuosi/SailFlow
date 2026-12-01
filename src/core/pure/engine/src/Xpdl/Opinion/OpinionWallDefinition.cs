using System.Collections.Generic;

namespace sailflow.xml
{
    /// <summary>
    /// 流程级批示墙配置（对应 <c>sf:opinionWall</c>）。
    /// 流程模型转换时挂入 <see cref="Process.OpinionWall"/>；落轨据此带 GroupKey。
    /// </summary>
    public class OpinionWallDefinition
    {
        public bool Enable { get; set; }

        /// <summary>TimeAsc / TimeDesc / GroupOrderThenTimeAsc</summary>
        public string SortMode { get; set; }

        public IList<OpinionGroupDefinition> Groups { get; set; } = new List<OpinionGroupDefinition>();

        /// <summary>有效开启 = enable ∧ 至少一组。</summary>
        public bool IsEffectivelyEnabled =>
            Enable && Groups != null && Groups.Count > 0;
    }

    public class OpinionGroupDefinition
    {
        public string Key { get; set; }
        public string Title { get; set; }
        public int Sort { get; set; }

        /// <summary>前端分组区高度 CSS（如 <c>170px</c>）；空=自适应。</summary>
        public string Height { get; set; }
    }

    /// <summary>节点级批示策略（对应 <c>sf:opinionPolicy</c>）。</summary>
    public class OpinionPolicyDefinition
    {
        public string GroupKey { get; set; }
        public bool AllowReply { get; set; }
        public bool AllowAttachment { get; set; }
        public bool RequireAuth { get; set; }
        public string SameUserMode { get; set; } = "ShowAll";
        public string SortMode { get; set; }
        public string DefaultComment { get; set; }
        public bool ShowAttitude { get; set; } = true;
        public string SignFields { get; set; } = "name,date,time";
        public IList<OpinionAttitudeDefinition> Attitudes { get; set; } = new List<OpinionAttitudeDefinition>();
    }

    public class OpinionAttitudeDefinition
    {
        public string Code { get; set; }
        public string Label { get; set; }
        public string BindVerb { get; set; }
        /// <summary>条件上下文键；缺省 <c>opinionAttitude</c>。</summary>
        public string VarKey { get; set; } = "opinionAttitude";
    }
}
