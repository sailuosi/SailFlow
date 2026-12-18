namespace sailflow.utils
{
    /// <summary>
    /// 写入 <see cref="sailflow.data.TrackEntity"/> 时，从 <see cref="FlowCommandContext"/> 读取的约定键。
    /// <c>sail.groupKey</c> 优先由引擎按流程定义 <c>sf:opinionPolicy</c> 解析；Conditions 仅作回落。
    /// 态度等仍可由前端/Host 写入 Conditions。
    /// </summary>
    public static class TrackContextKeys
    {
        /// <summary>办理意见（Conditions）；与 Task 一致。</summary>
        public const string Comment = "comment";

        /// <summary>自动审批意见（DynamicVariables）。</summary>
        public const string SailComment = "sail.comment";

        /// <summary>批示分组 key → GroupKey。</summary>
        public const string GroupKey = "sail.groupKey";

        /// <summary>分组标题快照（可选）。</summary>
        public const string GroupTitle = "sail.groupTitle";

        /// <summary>态度短码；亦接受默认条件键 <c>opinionAttitude</c>。</summary>
        public const string Attitude = "sail.attitude";

        /// <summary>态度条件上下文默认键（与批示区 varKey 缺省一致）。</summary>
        public const string OpinionAttitude = "opinionAttitude";

        /// <summary>
        /// 来源短码 → Source。仅 <see cref="FlowCommandContext.AdminOps"/>（Host/Job Elevate）可信；
        /// 普通客户端伪造忽略，默认 <see cref="TrackSources.User"/>。
        /// </summary>
        public const string TrackSource = "sail.trackSource";

        /// <summary>办理动词 Id → VerbId。</summary>
        public const string VerbId = "sail.verbId";

        /// <summary>签名图 URL。</summary>
        public const string SignPicUrl = "signPicUrl";

        /// <summary>签名图 URL（DynamicVariables 前缀风格）。</summary>
        public const string SailSignPicUrl = "sail.signPicUrl";

        /// <summary>
        /// UnitId。
        /// </summary>
        public const string UnitId = "unitId";
        /// <summary>
        /// UnitCode。
        /// </summary>
        public const string UnitCode = "unitCode";
        /// <summary>
        /// UnitName。
        /// </summary>
        public const string UnitName = "unitName";

        /// <summary>回复目标轨迹 Id → ReplyToTrackId。</summary>
        public const string ReplyToTrackId = "sail.replyToTrackId";

        /// <summary>
        /// Host 二次鉴权通过：1/true → AuthVerified=1。仅 AdminOps Elevate 后写入；客户端伪造忽略。
        /// </summary>
        public const string AuthVerified = "sail.authVerified";

        /// <summary>@提及快照 JSON → MentionsJson。</summary>
        public const string Mentions = "sail.mentions";
    }
}
