using System.Collections.Generic;

namespace sailflow.nextStep;
/// <summary>
/// 下一跳节点计算管道（Client 级 A 槽）：Prepare → Evaluator → Filter，注册序即执行序。
/// 单一正典入口 <c>UseNextStepRoute</c>；预览与发送共用。
/// </summary>
public interface INextStepRoutePipeline
{
    /// <summary>注册演算前 Prepare（写条件袋）。</summary>
    void AddPrepare(INextStepPrepare prepare, NextStepRouteOptions options);

    /// <summary>注册演算后候选 Filter。</summary>
    void AddFilter(INextStepFilter filter, NextStepRouteOptions options);

    /// <summary>注册条件表达式求值器（有序链；返回 null 交下一 Order）。</summary>
    void AddConditionEvaluator(IConditionEvaluator evaluator, NextStepRouteOptions options);

    /// <summary>R0：按序应用 Prepare（写 Conditions）。</summary>
    void Prepare(NextStepRouteContext ctx);

    /// <summary>
    /// 求值条件表达式。无注册 Evaluator 时抛 <see cref="System.InvalidOperationException"/>（须业务侧配置）。
    /// 全链 null → false。
    /// </summary>
    bool Evaluate(ConditionEvaluateContext ctx);

    /// <summary>R1：按序 Filter 候选（S2 接线；S0 可调用为空操作若无 Filter）。</summary>
    void Filter(NextStepRouteContext ctx, NextStepCandidateList candidates);

    /// <summary>
    /// 获取或设置 Evaluators。
    /// </summary>
    IReadOnlyList<(IConditionEvaluator Evaluator, NextStepRouteOptions Options)> Evaluators { get; }
}
