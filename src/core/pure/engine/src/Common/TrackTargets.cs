using System;
using System.Collections.Generic;
using System.Text;
using sailflow.hosting;

namespace sailflow.utils
{
    /// <summary>办理接收人快照，写入 <c>ti_targets</c>。</summary>
    public static class TrackTargets
    {
        /// <summary>从命令袋 <c>NextActivityPerformers</c> 收集接收人。</summary>
        public static string FromContext(FlowCommandContext context)
        {
            if (context?.NextActivityPerformers == null)
                return null;
            var list = new List<Performer>();
            foreach (var kv in context.NextActivityPerformers)
            {
                if (kv.Value == null)
                    continue;
                foreach (var p in kv.Value)
                {
                    if (p != null && !string.IsNullOrWhiteSpace(p.UserId))
                        list.Add(p);
                }
            }
            return FromPerformers(list);
        }

        /// <summary>序列化办理人列表；无人时返回 null。</summary>
        public static string FromPerformers(IEnumerable<Performer> performers)
        {
            if (performers == null)
                return null;
            var sb = new StringBuilder();
            sb.Append('[');
            var n = 0;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in performers)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.UserId))
                    continue;
                var id = p.UserId.Trim();
                if (!seen.Add(id))
                    continue;
                if (n > 0)
                    sb.Append(',');
                sb.Append("{\"userId\":\"").Append(Escape(id)).Append("\",\"userName\":\"")
                    .Append(Escape(p.UserName ?? id)).Append("\"}");
                n++;
            }
            sb.Append(']');
            return n == 0 ? null : sb.ToString();
        }

        /// <summary>序列化用户 Id/姓名对。</summary>
        public static string FromUsers(IEnumerable<(string UserId, string UserName)> users)
        {
            if (users == null)
                return null;
            var list = new List<Performer>();
            foreach (var u in users)
            {
                if (string.IsNullOrWhiteSpace(u.UserId))
                    continue;
                list.Add(new Performer(u.UserId, u.UserName ?? u.UserId));
            }
            return FromPerformers(list);
        }

        static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
