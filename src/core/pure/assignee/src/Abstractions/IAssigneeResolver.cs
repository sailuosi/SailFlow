using System.Collections.Generic;
using sailflow.utils;

namespace sailflow.assignee;

/// <summary>时刻 A：按 Type 查找待办人。内置实现禁止 sealed。</summary>
public interface IAssigneeResolver
{
    /// <summary>与 ConfigPair.Type 对应的字符串码。</summary>
    string Type { get; }

    /// <summary>
    /// 适用办理角色（0 主办 / 1 协办 / 2 知会）。
    /// null 或空集合 = 适用全部角色（默认）。
    /// </summary>
    IReadOnlyList<int>? ApplicableRoles => null;

    /// <summary>按上下文解析办理人列表。</summary>
    PerformerList Resolve(AssigneeResolveContext ctx);
}
