using sailflow.utils;

namespace sailflow.join;

/// <summary>BPMN 未配 Join Type 时按网关方向推断。</summary>
public static class JoinPolicyDefaults
{
    /// <summary>
    /// InferType。
    /// </summary>
    public static string InferType(GatewayDirectionEnum direction) =>
        direction switch
        {
            GatewayDirectionEnum.AndJoin => JoinPolicyTypeCodes.And,
            GatewayDirectionEnum.AndJoinMI => JoinPolicyTypeCodes.And,
            GatewayDirectionEnum.OrJoin => JoinPolicyTypeCodes.Or,
            GatewayDirectionEnum.XOrJoin => JoinPolicyTypeCodes.XOr,
            GatewayDirectionEnum.EOrJoin => JoinPolicyTypeCodes.EOr,
            _ => JoinPolicyTypeCodes.And
        };
}
