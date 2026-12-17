


namespace sailflow.run{
    /// <summary>
    /// 网关执行结果状态类
    /// </summary>
    internal enum NodeAutoExecutedStatus
    {
        /// <summary>
        /// 未知
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// 执行成功
        /// </summary>
        Successed = 1,

        /// <summary>
        /// 发生错误
        /// </summary>
        Failed = 2,

        /// <summary>
        /// 等待其它需要合并的分支
        /// </summary>
        WaitingForOthersJoin = 10,

        /// <summary>
        /// 后进的节点，不参与XOrJoin节点的运行
        /// </summary>
        FallBehindOfXOrJoin = 11,

        /// <summary>
        /// 不是强制分支(EOrJoin)
        /// </summary>
        NotForcedBrancheWhenEOrJoin = 13,

        /// <summary>
        /// 中间等待事件已挂起，待 Timer/Message/Signal/Conditional 刺激后再推进
        /// </summary>
        WaitingForStimulus = 14,

        /// <summary>
        /// EOrJoin 未配置 JoinPassType（Count/Forced）
        /// </summary>
        EOrJoinPassTypeRequired = 15
    }
}
