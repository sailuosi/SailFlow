using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.hooks;

namespace sailflow.biz.query
{
    /// <summary>流程抄送产品查询/写入（sf_proc_copyto）。</summary>
    public class SailCopytoService
    {
        public SailCopytoService(SailClient client)
        {
            Sail = client ?? throw new ArgumentNullException(nameof(client));
        }

        protected SailClient Sail { get; }

        public int CreateMany(IEnumerable<SailProcessCopytoEntity> rows)
        {
            var n = 0;
            var kit = Sail.UseRunSQL();
            var repo = kit.useRepo<SailProcessCopytoEntity>();
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.UserId)) continue;
                // Id 留 null，由 AutoKey=SailId 在 Insert 时发号写回
                if (string.IsNullOrWhiteSpace(row.ProcessCopytoId))
                    row.ProcessCopytoId = null;
                row.CreateTime ??= DateTime.Now;
                repo.Insert(row);
                n++;
                FireCopytoCreated(kit, row);
            }
            return n;
        }

        /// <summary>写入后触发抄送专用钩子（FlowHook OnCopytoCreated + CopytoNotifier Outbox）。</summary>
        void FireCopytoCreated(SQLBuilder kit, SailProcessCopytoEntity row)
        {
            if (row == null || string.IsNullOrWhiteSpace(row.UserId))
                return;

            var ctx = new CopytoNotifyContext
            {
                ProcessCopytoId = row.ProcessCopytoId,
                BizPK = row.BizPK,
                ProcessId = row.ProcessId,
                ProcessName = row.ProcessName,
                ProcessInstanceId = row.ProcessInstanceId,
                TaskId = row.TaskId,
                TaskName = row.TaskName,
                UserId = row.UserId,
                UserName = row.UserName,
                StartUserId = row.StartUserId,
                CreatorId = row.CreatorId,
                CreatorName = row.CreatorName,
                Reason = row.Reason,
                Kind = CopytoNotifyKind.Created
            };
            Sail.CapabilityDispatcher.FireCopytoLifecycle(kit, ctx);
        }

        public (IList<SailProcessCopytoEntity> Items, int Total) QueryMyPage(string userId, int pageIndex, int pageSize)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new ArgumentException("UserId is required.", nameof(userId));

            pageSize = pageSize > 0 ? pageSize : 20;
            pageIndex = pageIndex > 0 ? pageIndex : 1;

            var clip = Sail.UseRunSQL().useClip();
            clip.from<SailProcessCopytoEntity>(out var c)
                .where(() => c.UserId, userId.Trim())
                .orderByDesc(() => c.CreateTime);
            var page = clip.select(c).setPage(pageSize, pageIndex).queryPage();
            var items = (IList<SailProcessCopytoEntity>)(page.Items?.ToList() ?? new List<SailProcessCopytoEntity>());
            return (items, page.Total);
        }
    }
}
