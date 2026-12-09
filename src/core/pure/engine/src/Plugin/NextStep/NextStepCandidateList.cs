using System.Collections.Generic;

namespace sailflow.nextStep;

/// <summary>下一跳候选节点列表（演算结果容器）。</summary>
public sealed class NextStepCandidateList
{
    /// <summary>
    /// 获取或设置 Items。
    /// </summary>
    public IList<NextStepCandidate> Items { get; } = new List<NextStepCandidate>();
}
