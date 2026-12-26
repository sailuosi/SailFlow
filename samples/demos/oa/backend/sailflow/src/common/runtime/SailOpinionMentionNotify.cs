using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SleveenAdmin.Sailflow.Dto;
using SleveenAdmin.Sailflow.Hosting;
using SleveenAdmin.Sailflow.Integration.UnifiedReport;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 批示 @提及触达：主库 SysNotice（Account→Su_Id）+ 可选门户日程。
/// 不引用 System 程序集，用 SQL 直写通知表。
/// </summary>
public sealed class SailOpinionMentionNotify
{
    private readonly IOptions<SailHostOptions> _hostOpts;
    private readonly IOptions<UnifiedReportOptions> _portalOpts;
    private readonly UnifiedReportClient _portal;
    private readonly InboxNoticeWriter _inbox;
    private readonly ILogger<SailOpinionMentionNotify> _logger;

    public SailOpinionMentionNotify(
        IOptions<SailHostOptions> hostOpts,
        IOptions<UnifiedReportOptions> portalOpts,
        UnifiedReportClient portal,
        InboxNoticeWriter inbox,
        ILogger<SailOpinionMentionNotify> logger)
    {
        _hostOpts = hostOpts;
        _portalOpts = portalOpts;
        _portal = portal;
        _inbox = inbox;
        _logger = logger;
    }

    public void Notify(
        IEnumerable<OpinionMentionDto>? mentions,
        string? fromUserId,
        string? fromUserName,
        string? processInstanceId,
        string? trackId,
        string? msgPreview,
        string? bizChannel = null)
    {
        var list = (mentions ?? Enumerable.Empty<OpinionMentionDto>())
            .Where(m => m != null && !string.IsNullOrWhiteSpace(m.UserId))
            .GroupBy(m => m!.UserId!.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();
        if (list.Count == 0)
            return;

        var msgWay = string.IsNullOrWhiteSpace(_hostOpts.Value.OpinionMentionMsgWay)
            ? "1,4"
            : _hostOpts.Value.OpinionMentionMsgWay.Trim();
        var ways = msgWay.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var wantNotice = ways.Any(x => x == "1" || x == "2");
        var portalOn = _portalOpts.Value.Enabled && ways.Any(x => x == "4");

        try
        {
            var title = Truncate($"批示提及 · {fromUserName ?? "同事"}", 32);
            var body = Truncate(
                $"{fromUserName ?? "同事"}在流程批示中提及了你"
                + (string.IsNullOrWhiteSpace(msgPreview) ? "" : $"：{msgPreview.Trim()}")
                + (string.IsNullOrWhiteSpace(processInstanceId) ? "" : $"（实例 {processInstanceId}）"),
                2000);

            if (wantNotice)
                TryInsertSysNotice(list, fromUserId, fromUserName, title, body, processInstanceId, trackId);

            _logger.LogInformation(
                "Opinion @mention track={TrackId} users={Count} msgWay={MsgWay}",
                trackId,
                list.Count,
                msgWay);

            if (portalOn)
                _ = PushPortalAsync(list, fromUserId, fromUserName, processInstanceId, title, body, bizChannel);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Opinion @mention failed track={TrackId}", trackId);
        }
    }

    void TryInsertSysNotice(
        List<OpinionMentionDto> list,
        string? fromUserId,
        string? fromUserName,
        string title,
        string body,
        string? processInstanceId,
        string? trackId)
    {
        try
        {
            var link = string.IsNullOrWhiteSpace(processInstanceId)
                ? null
                : $"/sail/process-detail?processInstanceId={Uri.EscapeDataString(processInstanceId)}";
            _inbox.Deliver(new InboxDeliverRequest
            {
                Title = title,
                Content = body,
                Category = InboxNoticeWriter.CategoryMention,
                Link = link,
                SourceKey = string.IsNullOrWhiteSpace(trackId) ? null : $"mention:{trackId}",
                CreatorAccount = fromUserId,
                ReceiverAccounts = list.Select(m => m.UserId!.Trim()).ToList()
            });
            _ = fromUserName;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Opinion @SysNotice insert failed");
        }
    }

    async Task PushPortalAsync(
        List<OpinionMentionDto> list,
        string? fromUserId,
        string? fromUserName,
        string? processInstanceId,
        string title,
        string body,
        string? bizChannel)
    {
        try
        {
            var opts = _portalOpts.Value;
            var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var channel = string.IsNullOrWhiteSpace(bizChannel) ? opts.BizChannel : bizChannel;
            var tasks = list.Select(m =>
            {
                var uid = m.UserId!.Trim();
                var scheduleId = $"sail-opinion-@{processInstanceId}-{uid}-{Guid.CreateVersion7():N}";
                return new TaskInfoDto
                {
                    Name = title,
                    Type = opts.Type,
                    AppId = opts.AppId,
                    AppName = channel,
                    AppScheduleId = scheduleId,
                    PcUrl = PortalDeepLink.BuildPcUrl(opts, processInstanceId, taskId: null),
                    PhUrl = PortalDeepLink.BuildPhUrl(opts, processInstanceId, taskId: null),
                    ActivityName = "批示提及",
                    SourceType = "1",
                    State = "0",
                    StartTime = now,
                    UpdateTime = now,
                    CreateUserCode = fromUserId ?? "",
                    CreateUserName = fromUserName ?? "",
                    ReceiveUserCode = uid,
                    ReceiveUserName = m.UserName ?? uid,
                    OpenType = "",
                    RemindType = "0000",
                    SecLevel = "0",
                    SecLevelName = "普通代办",
                    CountUrl = ""
                };
            }).ToList();

            await _portal.AddSchedulesAsync(tasks).ConfigureAwait(false);
            _logger.LogInformation("Opinion @portal schedules={Count} pi={Pi}", tasks.Count, processInstanceId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Opinion @portal push failed pi={Pi}", processInstanceId);
        }
    }

    static string Truncate(string s, int max)
    {
        if (string.IsNullOrEmpty(s) || s.Length <= max)
            return s ?? "";
        return s[..max];
    }
}
