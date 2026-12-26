using Microsoft.Extensions.Logging;
using mooSQL.data;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.Notice;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 消息中心落库：主库 SysNotice / SysNoticeUser。
/// Sailflow 不引用 System 程序集，与 @提及相同走 SQL 直写。
/// </summary>
public sealed class InboxNoticeWriter
{
    public const string CategoryTodo = "todo";
    public const string CategoryCopyto = "copyto";
    public const string CategoryMention = "mention";
    public const string CategoryNotice = "notice";

    private readonly IInboxRealtimePush? _push;
    private readonly ILogger<InboxNoticeWriter> _logger;

    public InboxNoticeWriter(IInboxRealtimePush? push, ILogger<InboxNoticeWriter> logger)
    {
        _push = push;
        _logger = logger;
    }

    public InboxDeliverResult Deliver(InboxDeliverRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.ReceiverAccounts.Count == 0 && request.ReceiverUserIds.Count == 0)
            return InboxDeliverResult.Skipped;

        var kit = DBCash.useSQL(MooSqlSetup.DefaultPosition);
        var receivers = ResolveReceivers(kit, request);
        if (receivers.Count == 0)
            return InboxDeliverResult.Skipped;

        if (!string.IsNullOrWhiteSpace(request.SourceKey))
        {
            var existing = FindBySourceKey(kit, request.SourceKey);
            if (existing is { } noticeId)
            {
                if (request.ReopenExisting)
                {
                    Reopen(kit, noticeId, request, receivers);
                    Push(receivers, noticeId, request);
                    return new InboxDeliverResult(noticeId, receivers, true);
                }

                return InboxDeliverResult.Skipped;
            }
        }

        var id = Guid.CreateVersion7();
        var now = DateTime.Now;
        var creatorId = ResolveUserGuid(kit, request.CreatorAccount) ?? Guid.Empty;
        var title = Truncate(request.Title, 128);
        var content = Truncate(request.Content ?? string.Empty, 4000);

        kit.clear()
            .setTable("SysNotice")
            .set("Sn_Id", id)
            .set("Sn_Title", title)
            .set("Sn_Content", content)
            .set("Sn_Type", 2)
            .set("Sn_Status", 2)
            .set("Sn_CreateUserId", creatorId)
            .set("Sn_CreateTime", now)
            .set("Sn_PublishTime", now)
            .set("Sn_Category", request.Category)
            .set("Sn_Link", request.Link)
            .set("Sn_SourceKey", request.SourceKey)
            .doInsert();

        foreach (var uid in receivers)
        {
            kit.clear()
                .setTable("SysNoticeUser")
                .set("Snu_Id", Guid.CreateVersion7())
                .set("Snu_NoticeId", id)
                .set("Snu_UserId", uid)
                .set("Snu_IsRead", false)
                .doInsert();
        }

        Push(receivers, id, request);
        return new InboxDeliverResult(id, receivers, false);
    }

    /// <summary>一批投递完成后，按人合并推送（避免会签刷多条 Toast 事件）。</summary>
    public void PushBatch(IReadOnlyDictionary<Guid, InboxChangedNotice> lastByUser)
    {
        if (_push is null || lastByUser.Count == 0)
            return;

        foreach (var pair in lastByUser)
        {
            _ = _push.NotifyUsersAsync([pair.Key], pair.Value);
        }
    }

    public Guid? ResolveUserGuid(string? accountOrId)
    {
        var kit = DBCash.useSQL(MooSqlSetup.DefaultPosition);
        return ResolveUserGuid(kit, accountOrId);
    }

    void Reopen(SQLBuilder kit, Guid noticeId, InboxDeliverRequest request, List<Guid> receivers)
    {
        var now = DateTime.Now;
        kit.clear()
            .setTable("SysNotice")
            .set("Sn_Title", Truncate(request.Title, 128))
            .set("Sn_Content", Truncate(request.Content ?? string.Empty, 4000))
            .set("Sn_PublishTime", now)
            .set("Sn_Link", request.Link)
            .set("Sn_Category", request.Category)
            .whereGuid("Sn_Id", noticeId)
            .doUpdate();

        foreach (var uid in receivers)
        {
            var row = kit.clear()
                .setTable("SysNoticeUser")
                .select("Snu_Id")
                .whereGuid("Snu_NoticeId", noticeId)
                .whereGuid("Snu_UserId", uid)
                .queryRow();
            if (row == null)
            {
                kit.clear()
                    .setTable("SysNoticeUser")
                    .set("Snu_Id", Guid.CreateVersion7())
                    .set("Snu_NoticeId", noticeId)
                    .set("Snu_UserId", uid)
                    .set("Snu_IsRead", false)
                    .doInsert();
            }
            else
            {
                kit.clear()
                    .setTable("SysNoticeUser")
                    .set("Snu_IsRead", false)
                    .set("Snu_ReadTime", (DateTime?)null)
                    .whereGuid("Snu_NoticeId", noticeId)
                    .whereGuid("Snu_UserId", uid)
                    .doUpdate();
            }
        }
    }

    Guid? FindBySourceKey(SQLBuilder kit, string sourceKey)
    {
        try
        {
            var row = kit.clear()
                .setTable("SysNotice")
                .select("Sn_Id")
                .where("Sn_SourceKey", sourceKey)
                .queryRow();
            if (row == null) return null;
            var v = row["Sn_Id"];
            if (v is Guid id) return id;
            return Guid.TryParse(Convert.ToString(v), out var parsed) ? parsed : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Inbox sourceKey lookup failed key={Key}", sourceKey);
            throw;
        }
    }

    List<Guid> ResolveReceivers(SQLBuilder kit, InboxDeliverRequest request)
    {
        var set = new HashSet<Guid>();
        foreach (var id in request.ReceiverUserIds)
        {
            if (id != Guid.Empty) set.Add(id);
        }

        foreach (var account in request.ReceiverAccounts)
        {
            var uid = ResolveUserGuid(kit, account);
            if (uid is { } g) set.Add(g);
        }

        return set.ToList();
    }

    void Push(List<Guid> receivers, Guid noticeId, InboxDeliverRequest request)
    {
        if (_push is null || request.SuppressPush)
            return;

        _ = _push.NotifyUsersAsync(receivers, new InboxChangedNotice
        {
            Id = noticeId,
            Title = request.Title,
            Category = request.Category,
            Link = request.Link,
            BatchCount = 1
        });
    }

    internal static Guid? ResolveUserGuid(SQLBuilder kit, string? account)
    {
        if (string.IsNullOrWhiteSpace(account)) return null;
        if (Guid.TryParse(account, out var g) && g != Guid.Empty) return g;
        try
        {
            var row = kit.clear()
                .setTable("SysUser")
                .select("Su_Id")
                .where("Su_Account", account.Trim())
                .where("Su_Status", 1)
                .queryRow();
            if (row == null) return null;
            var v = row["Su_Id"];
            if (v is Guid id) return id;
            return Guid.TryParse(Convert.ToString(v), out var parsed) ? parsed : null;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"解析用户失败 account={account}", ex);
        }
    }

    static string Truncate(string s, int max)
    {
        if (string.IsNullOrEmpty(s) || s.Length <= max)
            return s ?? string.Empty;
        return s[..max];
    }
}

public sealed class InboxDeliverRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Content { get; set; }
    public string Category { get; set; } = InboxNoticeWriter.CategoryNotice;
    public string? Link { get; set; }
    public string? SourceKey { get; set; }
    public string? CreatorAccount { get; set; }
    public List<string> ReceiverAccounts { get; set; } = [];
    public List<Guid> ReceiverUserIds { get; set; } = [];
    public bool ReopenExisting { get; set; }
    public bool SuppressPush { get; set; }
}

public readonly record struct InboxDeliverResult(Guid NoticeId, IReadOnlyList<Guid> Receivers, bool Reopened)
{
    public static InboxDeliverResult Skipped { get; } = new(Guid.Empty, [], false);

    public bool Delivered => NoticeId != Guid.Empty;
}
