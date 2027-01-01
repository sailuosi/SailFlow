using sailflow.expr;
using sailflow.utils;

namespace sailflow.assignee.Builtin;

/// <summary>
/// 表达式取人。Params：
/// - userIdsField：直接从 Conditions 取逗号分隔 userId；
/// - expression：经 <c>IExpressionEngine.Interpolate</c> 求值为 userId 列表。
/// 禁止 sealed。
/// </summary>
public class ExpressionAssigneeResolver : IAssigneeResolver
{
    public virtual string Type => AssigneeResolveTypeCodes.Expression;

    public virtual PerformerList Resolve(AssigneeResolveContext ctx)
    {
        var groupRole = ConfigPairParams.GetString(ctx.Config, "groupRole", GroupRoles.Member);
        var groupId = ConditionBag.Get(ctx, ConfigPairParams.GetString(ctx.Config, "groupIdField"));

        var field = ConfigPairParams.GetString(ctx.Config, "userIdsField");
        if (!string.IsNullOrEmpty(field))
        {
            var raw = ConditionBag.Get(ctx, field);
            return ConditionBag.ToPerformers(ConditionBag.SplitIds(raw), groupId, groupRole);
        }

        var expression = ConfigPairParams.GetString(ctx.Config, "expression");
        if (string.IsNullOrWhiteSpace(expression))
            return new PerformerList();

        var dict = ctx.Context?.Conditions
                   ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var engine = ExpressionEngineRequire.GetRequired(ctx.Sail);
        var replaced = engine.Interpolate(expression, dict);

        replaced = (replaced ?? string.Empty).Trim().Trim('"').Trim('\'');
        return ConditionBag.ToPerformers(ConditionBag.SplitIds(replaced), groupId, groupRole);
    }
}
