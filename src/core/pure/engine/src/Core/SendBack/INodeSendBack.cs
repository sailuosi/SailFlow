namespace sailflow.run;
/// <summary>
/// B · 退回节点执行表面（工厂 Create 产物）：按已选定的退回目标执行节点态与轨迹回写。
/// </summary>
public interface INodeSendBack
{
    /// <summary>执行退回。</summary>
    void Execute();
}
