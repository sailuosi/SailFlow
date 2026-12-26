namespace SleveenAdmin.Foundation.Notice;

/// <summary>按用户 Guid 向消息中心 Hub 推送 inboxChanged。</summary>
public interface IInboxRealtimePush
{
    Task NotifyUsersAsync(
        IReadOnlyCollection<Guid> userIds,
        InboxChangedNotice notice,
        CancellationToken cancellationToken = default);
}
