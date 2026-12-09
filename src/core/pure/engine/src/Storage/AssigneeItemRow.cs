namespace sailflow.storage
{
    /// <summary>
    /// 办理人项集行（Preselect / Picked 共用投影；不含宿主表主键）。
    /// </summary>
    public sealed class AssigneeItemRow
    {
        /// <summary>
        /// 获取或设置 UserId。
        /// </summary>
        public string UserId { get; set; }

        /// <summary>
        /// 获取或设置 UserName。
        /// </summary>
        public string UserName { get; set; }

        /// <summary>
        /// 获取或设置 GroupId。
        /// </summary>
        public string GroupId { get; set; }

        /// <summary>
        /// 获取或设置 GroupName。
        /// </summary>
        public string GroupName { get; set; }

        /// <summary>
        /// 获取或设置 GroupRole。
        /// </summary>
        public string GroupRole { get; set; }

        /// <summary>
        /// 获取或设置 UnitId。
        /// </summary>
        public string UnitId { get; set; }

        /// <summary>
        /// 获取或设置 UnitCode。
        /// </summary>
        public string UnitCode { get; set; }

        /// <summary>
        /// 获取或设置 UnitName。
        /// </summary>
        public string UnitName { get; set; }

        /// <summary>
        /// 获取或设置 Weight。
        /// </summary>
        public decimal Weight { get; set; } = 1m;

        /// <summary>
        /// 获取或设置 SortNo。
        /// </summary>
        public int SortNo { get; set; }
    }
}
