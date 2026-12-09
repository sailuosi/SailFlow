namespace sailflow.nextStep;
/// <summary>
/// 下一跳演算前准备（R0）：向条件袋写入键值（Client 级 IfCondition，与请求级 <c>RunBuilder.IfCondition</c> 同袋）。
/// 只写袋，不改候选列表、不伪造令牌；推荐基类 <see cref="NextStepPrepare"/>。
/// </summary>
public interface INextStepPrepare
{
    /// <summary>Options 已命中后的第二道门；默认 true。</summary>
    bool IsMatch(NextStepRouteContext ctx);

    /// <summary>写入/合并条件袋，供后续连线条件求值使用。</summary>
    void Prepare(NextStepRouteContext ctx);
}
