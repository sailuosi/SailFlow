using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.utils;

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
            using var kit = Sail.UseRunSQL();
            kit.beginTransaction();
            try
            {
                var n = CreateMany(kit, rows);
                kit.commit();
                return n;
            }
            catch
            {
                try
                {
                    if (kit.InTransaction)
                        kit.rollback();
                }
                catch
                {
                    // dispose 仍会尽力收尾
                }
                throw;
            }
        }

        /// <summary>在办理 kit 上写入抄送并点火；跟调用方事务。</summary>
        public int CreateMany(SQLBuilder kit, IEnumerable<SailProcessCopytoEntity> rows)
        {
            if (kit == null)
                throw new ArgumentNullException(nameof(kit));
            if (rows == null)
                return 0;

            var n = 0;
            var repo = kit.useRepo<SailProcessCopytoEntity>();
            var inserted = new List<SailProcessCopytoEntity>();
            foreach (var row in rows)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.UserId)) continue;
                if (string.IsNullOrWhiteSpace(row.ProcessCopytoId))
                    row.ProcessCopytoId = null!;
                row.CreateTime ??= DateTime.Now;
                repo.Insert(row);
                n++;
                inserted.Add(row);
                FireCopytoCreated(kit, row);
            }
            WriteCopytoTracks(kit, inserted);
            return n;
        }

        void WriteCopytoTracks(SQLBuilder kit, IList<SailProcessCopytoEntity> rows)
        {
            if (rows == null || rows.Count == 0)
                return;

            foreach (var group in rows.GroupBy(r => r.ProcessInstanceId ?? "", StringComparer.OrdinalIgnoreCase))
            {
                var first = group.FirstOrDefault();
                if (first == null || string.IsNullOrWhiteSpace(first.ProcessInstanceId))
                    continue;

                var pi = Sail.ManagerFactory.ProcessInstances.GetById(kit, first.ProcessInstanceId);
                if (pi == null)
                    continue;

                var ai = ResolveCopytoHang(kit, first);
                if (ai == null)
                    continue;

                var ctx = new FlowCommandContext
                {
                    UserId = first.CreatorId,
                    UserName = first.CreatorName,
                    TaskId = first.TaskId,
                    BizPK = first.BizPK,
                    ProcessId = first.ProcessId,
                    ProcessInstanceId = first.ProcessInstanceId
                };
                var targets = TrackTargets.FromUsers(group.Select(r => (r.UserId, r.UserName)));
                Sail.ManagerFactory.Transitions.InsertCommandTrack(
                    kit, pi, ai, ctx, TrackKinds.Copyto, "Copyto", targets);
            }
        }

        ActivityInstanceEntity? ResolveCopytoHang(SQLBuilder kit, SailProcessCopytoEntity row)
        {
            if (!string.IsNullOrWhiteSpace(row.TaskId))
            {
                var view = Sail.ManagerFactory.Tasks.GetTaskView(kit, row.TaskId);
                if (view != null && !string.IsNullOrWhiteSpace(view.ActivityInstanceId))
                {
                    var fromTask = Sail.ManagerFactory.Activities.GetById(kit, view.ActivityInstanceId);
                    if (fromTask != null)
                        return fromTask;
                }
            }

            var list = Sail.ManagerFactory.Activities.GetActivityInstanceList(kit, row.ProcessInstanceId);
            if (list == null || list.Count == 0)
                return null;
            return list.OrderByDescending(a => a.CreatedDateTime).FirstOrDefault();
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
            FillBizKeysFromInstance(kit, ctx);
            Sail.CapabilityDispatcher.FireCopytoLifecycle(kit, ctx);
        }

        void FillBizKeysFromInstance(SQLBuilder kit, CopytoNotifyContext ctx)
        {
            if (kit == null || ctx == null || string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
                return;
            try
            {
                var pi = Sail.ManagerFactory.ProcessInstances.GetById(kit, ctx.ProcessInstanceId.Trim());
                if (pi == null)
                    return;
                ctx.BizChannel ??= pi.BizChannel;
                ctx.Version ??= pi.Version;
                ctx.ProcessId ??= pi.ProcessId;
                ctx.BizPK ??= pi.BizPK;
            }
            catch
            {
                // 补业务键失败不阻断抄送写入
            }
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
