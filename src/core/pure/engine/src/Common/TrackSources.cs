namespace sailflow.utils
{
    /// <summary>
    /// 轨迹来源短码（写入 <see cref="sailflow.data.TrackEntity.Source"/> / <c>ti_source</c>）。
    /// </summary>
    public static class TrackSources
    {
        public const string User = "User";
        public const string SystemAuto = "SystemAuto";
        public const string SameUserSkip = "SameUserSkip";
        public const string EmptyAssign = "EmptyAssign";
        public const string Timeout = "Timeout";

        /// <summary>系统代办落款固定文案（批示墙主姓名）。</summary>
        public const string SystemDisplayName = "系统";
    }
}
