namespace sailflow.nextStep;
/// <summary>
/// 下一跳演算后候选处置（R1）：收窄/标注/排序候选节点；禁止静默删 And 必达支，禁止插入不可达 ActivityId。
/// 与 Prepare（写条件袋）、Assignee（算人）、Gate（发送前拒绝）正交；预览与发送同源。
/// </summary>
public interface INextStepFilter
{
    /// <summary>Options 已命中后的第二道门；默认 true。</summary>
    bool IsMatch(NextStepRouteContext ctx);

    /// <summary>处置候选集合（可移除、禁用、排序、写诊断）。</summary>
    void Filter(NextStepRouteContext ctx, NextStepCandidateList candidates);
}
