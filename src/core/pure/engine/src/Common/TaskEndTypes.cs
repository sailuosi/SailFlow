namespace sailflow.utils
{
    /// <summary>
    /// 任务结束类型码（string；写入 <c>TaskEntity.EndType</c>）。
    /// 与 <see cref="TaskStateEnum"/> 正交：State 管态机，本码解释原因。
    /// </summary>
    public static class TaskEndTypes
    {
        /// <summary>
        /// SelfComplete。
        /// </summary>
        public const string SelfComplete = "SelfComplete";
        /// <summary>
        /// RaceTaken。
        /// </summary>
        public const string RaceTaken = "RaceTaken";
        /// <summary>认领/承办（TakeOn）：同活动（或同组）他人待办被独占关闭。</summary>
        public const string TakeOnTaken = "TakeOnTaken";
        /// <summary>
        /// ProxyTaken。
        /// </summary>
        public const string ProxyTaken = "ProxyTaken";
        /// <summary>
        /// DelegatedOut。
        /// </summary>
        public const string DelegatedOut = "DelegatedOut";
        /// <summary>
        /// TransferredOut。
        /// </summary>
        public const string TransferredOut = "TransferredOut";
        /// <summary>
        /// Removed。
        /// </summary>
        public const string Removed = "Removed";
        /// <summary>扁平抬席：原节点直属待办迁到发起人容器 AI。</summary>
        public const string SignedForwardOut = "SignedForwardOut";
        /// <summary>
        /// ConsultRecalled。
        /// </summary>
        public const string ConsultRecalled = "ConsultRecalled";
        /// <summary>
        /// ActivityCancelled。
        /// </summary>
        public const string ActivityCancelled = "ActivityCancelled";
        /// <summary>节点离开时按 roleLeave=Complete 系统代阅办结协办/知会。</summary>
        public const string ActivityAutoCompleted = "ActivityAutoCompleted";
        /// <summary>
        /// Withdrawn。
        /// </summary>
        public const string Withdrawn = "Withdrawn";
        /// <summary>
        /// SendBacked。
        /// </summary>
        public const string SendBacked = "SendBacked";
    }
}

