namespace sailflow.assignee
{
    /// <summary>
    /// 时刻 B 只读席位快照（窄投影）。Leave / EffectiveWeight 只读本类型，不塞整颗 TaskEntity。
    /// </summary>
    public sealed class LeaveSeatSnapshot
    {
        /// <summary>
        /// 获取或设置 SignId。
        /// </summary>
        public string SignId { get; init; }
        /// <summary>
        /// 获取或设置 SignName。
        /// </summary>
        public string SignName { get; init; }

        /// <summary>票权；缺省按 1。</summary>
        public decimal Weight { get; init; } = 1m;

        /// <summary>所代理根 SignId；空=自己是根。</summary>
        public string ProxySignId { get; init; }

        /// <summary>
        /// 获取或设置 Agreed。
        /// </summary>
        public bool Agreed { get; init; }
        /// <summary>
        /// 获取或设置 Refused。
        /// </summary>
        public bool Refused { get; init; }

        /// <summary>弃权：不增 A/R，仍入分母；席位已结清。</summary>
        public bool Abstain { get; init; }

        /// <summary>已关闭/取消等，不计打开席。</summary>
        public bool ClosedOrCancelled { get; init; }

        /// <summary>
        /// 获取或设置 TaskId。
        /// </summary>
        public string TaskId { get; init; }
        /// <summary>
        /// 获取或设置 ActivityInstanceId。
        /// </summary>
        public string ActivityInstanceId { get; init; }
        /// <summary>
        /// 获取或设置 GroupId。
        /// </summary>
        public string GroupId { get; init; }

        /// <summary>组角色（如 Leader / Member）；Captain Leave 关卡匹配用。</summary>
        public string GroupRole { get; init; }
    }
}
