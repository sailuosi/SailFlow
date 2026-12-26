using Microsoft.AspNetCore.SignalR;
using mooSQL.data;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Foundation.Notice;
using SleveenAdmin.System.Notice.DBLayer;
using SleveenAdmin.System.Notice.Hubs;

namespace SleveenAdmin.System.Notice.Service;

[Singleton]
public sealed class InboxRealtimePush : IInboxRealtimePush
{
    private readonly IHubContext<MessageHub> _hub;
    private readonly DBInsCash _cash;

    public InboxRealtimePush(IHubContext<MessageHub> hub, DBInsCash cash)
    {
        _hub = hub;
        _cash = cash;
    }

    public async Task NotifyUsersAsync(
        IReadOnlyCollection<Guid> userIds,
        InboxChangedNotice notice,
        CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0)
            return;

        var repo = _cash.getInstance(MooSqlSetup.DefaultPosition).useRepo<SysNoticeUser>();
        foreach (var userId in userIds.Distinct())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var unread = repo.Count(nu => nu.UserId == userId && !nu.IsRead);
            await _hub.Clients.User(userId.ToString()).SendAsync(
                "inboxChanged",
                new
                {
                    id = notice.Id,
                    title = notice.Title,
                    category = notice.Category,
                    link = notice.Link,
                    unreadCount = unread,
                    batchCount = notice.BatchCount
                },
                cancellationToken);
        }
    }
}
