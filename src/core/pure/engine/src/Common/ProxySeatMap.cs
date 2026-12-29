using System;
using System.Collections.Generic;
using sailflow.data;

namespace sailflow.utils
{
    /// <summary>单一活动实例的主办席位快照。只沿唯一的代理指向找根，不按办理人合并任务。</summary>
    internal sealed class ProxySeatMap
    {
        readonly Dictionary<string, TaskEntity> parents = new(StringComparer.OrdinalIgnoreCase);

        internal ProxySeatMap(IEnumerable<TaskEntity> seats)
        {
            foreach (var seat in seats)
            {
                if (string.IsNullOrWhiteSpace(seat.SignId) || !AssigneeRoleHelper.EntersLeaveSeats(seat.AssigneeRole))
                    continue;
                var key = seat.SignId.Trim();
                // 同人任多席时 ProxySignId 无法指明其中一席，不受任务查询顺序影响。
                if (!parents.TryAdd(key, seat))
                    parents[key] = null;
            }
        }

        internal TaskEntity Root(TaskEntity seat)
        {
            // 与计权的查找深度一致。缺根、歧义、环和超深链都不能作为旁关依据。
            for (var depth = 0; seat != null && depth <= 32; depth++)
            {
                if (string.IsNullOrWhiteSpace(seat.SignId))
                    return null;
                if (string.IsNullOrWhiteSpace(seat.ProxySignId))
                    return seat;
                if (!parents.TryGetValue(seat.ProxySignId.Trim(), out seat))
                    return null;
            }
            return null;
        }
    }
}
