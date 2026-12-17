

namespace sailflow.run{
    /// <summary>
    /// 节点自动执行结果类
    /// </summary>
    internal class NodeAutoExecutedResult
    {
        internal string Message
        {
            get;
            set;
        }

        internal NodeAutoExecutedStatus Status
        {
            get;
            set;
        }

        private NodeAutoExecutedResult(NodeAutoExecutedStatus status,
            string message)
        {
            Status = status;
            Message = message;
        }

        internal static NodeAutoExecutedResult CreateGatewayExecutedResult(NodeAutoExecutedStatus status)
        {
            switch (status)
            {
                case NodeAutoExecutedStatus.Successed:
                    return new NodeAutoExecutedResult(NodeAutoExecutedStatus.Successed, "Gateway executed successfully!");
                case NodeAutoExecutedStatus.FallBehindOfXOrJoin:
                    return new NodeAutoExecutedResult(
                        NodeAutoExecutedStatus.FallBehindOfXOrJoin,
                        "Late arrival ignored after join left (or XOr fall-behind).");
                case NodeAutoExecutedStatus.WaitingForOthersJoin:
                    return new NodeAutoExecutedResult(
                        NodeAutoExecutedStatus.WaitingForOthersJoin,
                        "Waiting for other join branches.");
                case NodeAutoExecutedStatus.NotForcedBrancheWhenEOrJoin:
                    return new NodeAutoExecutedResult(
                        NodeAutoExecutedStatus.NotForcedBrancheWhenEOrJoin,
                        "Not a forced branch for EOrJoin.");
                case NodeAutoExecutedStatus.WaitingForStimulus:
                    return new NodeAutoExecutedResult(
                        NodeAutoExecutedStatus.WaitingForStimulus,
                        "Intermediate catch/timer waiting for external stimulus.");
                case NodeAutoExecutedStatus.Failed:
                    return new NodeAutoExecutedResult(
                        NodeAutoExecutedStatus.Failed,
                        "Gateway execution failed.");
                default:
                    return new NodeAutoExecutedResult(NodeAutoExecutedStatus.Unknown, "Unknown Gateway executing status!");
            }
        }
    }
}
