

namespace sailflow.run{
    /// <summary>
    /// Node Auto Executed Result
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
            NodeAutoExecutedResult result = new NodeAutoExecutedResult(NodeAutoExecutedStatus.Unknown, "Unknown Gateway executing status!");
            switch (status)
            {
                case NodeAutoExecutedStatus.Successed:
                    result = new NodeAutoExecutedResult(NodeAutoExecutedStatus.Successed, "Gateway executed successfully!");
                    break;
                case NodeAutoExecutedStatus.FallBehindOfXOrJoin:
                    result = new NodeAutoExecutedResult(
                        NodeAutoExecutedStatus.FallBehindOfXOrJoin,
                        "Late arrival ignored after join left (or XOr fall-behind).");
                    break;
                case NodeAutoExecutedStatus.Failed:
                    result = new NodeAutoExecutedResult(
                        NodeAutoExecutedStatus.Failed,
                        "Gateway execution failed.");
                    break;
                default:
                    break;
            }
            return result;
        }
    }
}
