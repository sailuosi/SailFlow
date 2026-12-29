using Microsoft.Extensions.Logging;
using sailflow.data;
using sailflow.hosting;
using sailflow.hooks;
using SleveenAdmin.Foundation.Notice;
using SleveenAdmin.Sailflow.Hosting;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Hooks;

/// <summary>
/// 动作批待办 → 消息中心。失败抛出供 Outbox 重试。
/// Entrusted 为关原人，不新发待办信；新办理人走 Created。
/// </summary>
public sealed class OaInboxTasksNotifier : ITasksNotifier
{
    public const string NotifierName = "sail.oa.inbox";

    private readonly IServiceProvider _services;
    private readonly InboxNoticeWriter _writer;
    private readonly ILogger<OaInboxTasksNotifier> _logger;

    public OaInboxTasksNotifier(
        IServiceProvider services,
        InboxNoticeWriter writer,
        ILogger<OaInboxTasksNotifier> logger)
    {
        _services = services;
        _writer = writer;
        _logger = logger;
    }

    public string Name => NotifierName;

    public string Title => "消息中心待办";

    public Task NotifyAsync(TasksNotifyContext ctx, CancellationToken ct)
    {
        if (ctx?.Items == null || ctx.Items.Count == 0)
            return Task.CompletedTask;

        var sail = _services.GetService(typeof(SailClient)) as SailClient;
        if (sail != null && sail.IsProcessDebugByInstance(ctx.ProcessInstanceId))
            return Task.CompletedTask;

        var lastByUser = new Dictionary<Guid, InboxChangedNotice>();

        foreach (var item in ctx.Items)
        {
            ct.ThrowIfCancellationRequested();
            if (item == null)
                continue;

            if (item.Kind is TaskNotifyKind.Completed or TaskNotifyKind.Cancelled or TaskNotifyKind.Entrusted)
                continue;

            if (item.Kind is not (TaskNotifyKind.Created or TaskNotifyKind.Reopened or TaskNotifyKind.Urged))
                continue;

            if (string.IsNullOrWhiteSpace(item.SignId) || string.IsNullOrWhiteSpace(item.TaskId))
                continue;

            // 同一批通知中被熔合、拆群立即关闭的临时待办不再推送。
            if (ctx.Items.Any(x => x != null && x.TaskId == item.TaskId
                && x.Kind is TaskNotifyKind.Completed or TaskNotifyKind.Cancelled)) continue;
            var activityName = ResolveActivityName(sail, item);
            var isUrge = item.Kind == TaskNotifyKind.Urged;
            var title = isUrge ? $"催办 · {activityName}" : $"待办 · {activityName}";
            var content = BuildContent(item, activityName, isUrge);
            var link = BuildLink(item);
            var sourceKey = isUrge
                ? $"todo:{item.TaskId}:urged"
                : $"todo:{item.TaskId}:created";
            var reopen = item.Kind is TaskNotifyKind.Reopened || isUrge;

            var result = _writer.Deliver(new InboxDeliverRequest
            {
                Title = title,
                Content = content,
                Category = InboxNoticeWriter.CategoryTodo,
                Link = link,
                SourceKey = sourceKey,
                CreatorAccount = item.OperatorId,
                ReceiverAccounts = [item.SignId.Trim()],
                ReopenExisting = reopen,
                SuppressPush = true
            });

            if (!result.Delivered)
                continue;

            foreach (var uid in result.Receivers)
            {
                if (lastByUser.TryGetValue(uid, out var prev))
                {
                    prev.BatchCount += 1;
                    prev.Title = $"你有 {prev.BatchCount} 条新待办";
                    prev.Link = link;
                    prev.Id = result.NoticeId;
                }
                else
                {
                    lastByUser[uid] = new InboxChangedNotice
                    {
                        Id = result.NoticeId,
                        Title = title,
                        Category = InboxNoticeWriter.CategoryTodo,
                        Link = link,
                        BatchCount = 1
                    };
                }
            }
        }

        _writer.PushBatch(lastByUser);
        _logger.LogDebug(
            "OaInbox batch pi={Pi} items={Count} users={Users}",
            ctx.ProcessInstanceId, ctx.Items.Count, lastByUser.Count);
        return Task.CompletedTask;
    }

    static string ResolveActivityName(SailClient? sail, TaskNotifyContext item)
    {
        if (sail != null && !string.IsNullOrWhiteSpace(item.TaskId))
        {
            try
            {
                using var kit = sail.UseRunSQL();
                var task = sail.ManagerFactory.Tasks.GetTaskView(kit, item.TaskId);
                if (!string.IsNullOrEmpty(task?.FissionCohortId))
                {
                    var group = sail.Storages.GetRequired<sailflow.storage.IFissionCohortStorage>().GetById(kit, task.FissionCohortId);
                    if (group != null) return $"{task.ActivityName} · {group.ItemCount} 条";
                }
                if (!string.IsNullOrWhiteSpace(task?.ActivityName))
                    return task.ActivityName;
            }
            catch
            {
                // 任务可能已关，回落节点编码
            }
        }

        if (!string.IsNullOrWhiteSpace(item.ActivityCode))
            return item.ActivityCode;
        if (!string.IsNullOrWhiteSpace(item.ProcessCode))
            return item.ProcessCode;
        return "流程办理";
    }

    static string BuildContent(TaskNotifyContext item, string activityName, bool urge)
    {
        var who = string.IsNullOrWhiteSpace(item.OperatorName) ? item.OperatorId : item.OperatorName;
        var head = urge ? $"{who} 催办了待办" : "你有一条新的待办";
        return $"{head}：{activityName}"
            + (string.IsNullOrWhiteSpace(item.BizChannel) ? "" : $"（{item.BizChannel}）");
    }

    static string? BuildLink(TaskNotifyContext item)
    {
        if (string.IsNullOrWhiteSpace(item.TaskId) || string.IsNullOrWhiteSpace(item.ProcessInstanceId))
            return "/sail/task-todo";
        return $"/sail/task/{Uri.EscapeDataString(item.ProcessInstanceId)}/{Uri.EscapeDataString(item.TaskId)}";
    }
}
