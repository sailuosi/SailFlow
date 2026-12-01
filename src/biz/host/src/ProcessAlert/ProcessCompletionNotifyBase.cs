using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using mooSQL.data;
using sailflow.data;
using sailflow.events;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.msg.SideEffect;
using sailflow.utils;

namespace sailflow.biz.ProcessAlert;

/// <summary>
/// 办结通知骨架：主路径解析配置/收件人/模版并入队；消费端按通道调用宿主 <see cref="PushAsync"/>。
/// 注册须 <see cref="BestEffortHookRegistration"/>（Mode=Sync）。
/// </summary>
public abstract class ProcessCompletionNotifyBase : BestEffortFlowHookBase<ProcessCompletionNotifyPayload>
{
    public const string HookName = "sail.process.completionNotify";

    protected ProcessCompletionNotifyBase(SailClient client, BestEffortChannelOptions? options = null)
        : base(options ?? new BestEffortChannelOptions())
    {
        Client = client ?? throw new ArgumentNullException(nameof(client));
    }

    protected SailClient Client { get; }

    public override string Name => HookName;

    public override string Title => "流程办结通知";

    /// <summary>主路径：同事务读实例与任务、解析 XML，产出可入队载荷。</summary>
    protected sealed override bool TryCreatePayload(
        FlowHookContext ctx,
        out ProcessCompletionNotifyPayload payload)
    {
        payload = null!;
        if (ctx == null)
            return false;
        if (ctx.EventType != EventFireTypeEnum.OnProcessCompleted
            && ctx.EventType != EventFireTypeEnum.OnProcessClosed)
            return false;
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            return false;
        if (ctx.Kit == null)
            return false;

        try
        {
            var pi = ctx.Kit.findRowById<ProcessInstanceEntity>(ctx.ProcessInstanceId.Trim());
            if (pi == null)
                return false;

            var xmlDoc = TryLoadProcessXml(ctx.Kit, pi.ProcessId, pi.Version);
            var config = ProcessAlertXml.ParseCompletionNotify(xmlDoc);
            if (!config.IsEnabled)
                return false;

            var recipients = ResolveRecipients(ctx.Kit, pi, config);
            if (recipients.Count == 0)
                return false;

            var draft = new ProcessCompletionNotifyPayload
            {
                EventType = ctx.EventType,
                ProcessInstanceId = pi.ProcessInstanceId ?? ctx.ProcessInstanceId.Trim(),
                ProcessId = pi.ProcessId ?? ctx.ProcessId ?? "",
                ProcessCode = ctx.ProcessCode,
                Version = pi.Version ?? ctx.Version,
                ProcessName = pi.ProcessName,
                Title = pi.Title,
                BizType = pi.BizType,
                BizChannel = FirstNonEmpty(pi.BizChannel, ctx.BizChannel),
                BizPK = FirstNonEmpty(pi.BizPK, ctx.BizPK),
                BizCode = pi.BizCode,
                BizName = pi.BizName,
                StarterId = pi.CreatedUserId,
                StarterName = pi.CreatedUserName,
                EndedUserId = pi.EndedUserId,
                EndedUserName = pi.EndedUserName,
                EndedAt = pi.EndedDateTime,
                Recipients = recipients,
                Channels = config.EffectiveChannels,
                Config = config
            };

            var tokens = ProcessCompletionNotifyTemplate.BuildTokens(draft);
            draft.Subject = ProcessCompletionNotifyTemplate.RenderSubject(config.SubjectTemplate, tokens);
            draft.Body = ProcessCompletionNotifyTemplate.RenderBody(config.BodyTemplate, tokens);

            payload = draft;
            return true;
        }
        catch (Exception ex)
        {
            Trace.TraceWarning(
                $"[sailflow.biz] {Name} TryCreatePayload failed pi={ctx.ProcessInstanceId}: {ex.Message}");
            return false;
        }
    }

    /// <summary>消费端：按通道推送；单通道失败不阻断其它通道。</summary>
    protected sealed override async Task ConsumeAsync(
        ProcessCompletionNotifyPayload payload,
        CancellationToken cancellationToken)
    {
        if (payload == null || payload.Channels == null || payload.Channels.Count == 0)
            return;

        foreach (var channel in payload.Channels)
        {
            if (channel.IsEmpty)
                continue;
            try
            {
                await PushAsync(payload, channel, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(
                    $"[sailflow.biz] {Name} PushAsync failed channel={channel.Code} pi={payload.ProcessInstanceId}: {ex.Message}");
            }
        }
    }

    /// <summary>宿主必须实现：按通知方式投递（消息 / 邮件 / 短信等）。</summary>
    protected abstract Task PushAsync(
        ProcessCompletionNotifyPayload payload,
        ProcessCompletionNotifyChannel channel,
        CancellationToken cancellationToken);

    /// <summary>合并发起人、办理人、自定义收件人（按 UserId 去重，先到优先）。</summary>
    protected virtual IReadOnlyList<ProcessCompletionNotifyPerson> ResolveRecipients(
        SQLBuilder kit,
        ProcessInstanceEntity pi,
        ProcessCompletionNotifyConfig config)
    {
        var list = new List<ProcessCompletionNotifyPerson>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(ProcessCompletionNotifyPerson? person)
        {
            if (person == null || string.IsNullOrWhiteSpace(person.UserId))
                return;
            var id = person.UserId.Trim();
            if (!seen.Add(id))
                return;
            person.UserId = id;
            list.Add(person);
        }

        if (config.NotifyStarterOnEnd)
            Add(ResolveStarter(pi));

        if (config.NotifyHandlersOnEnd)
        {
            foreach (var h in ResolveHandlers(kit, pi))
                Add(h);
        }

        foreach (var c in ResolveCustom(config))
            Add(c);

        return list;
    }

    /// <summary>发起人 ← PI CreatedUser*。</summary>
    protected virtual ProcessCompletionNotifyPerson? ResolveStarter(ProcessInstanceEntity pi)
    {
        if (pi == null || string.IsNullOrWhiteSpace(pi.CreatedUserId))
            return null;
        return new ProcessCompletionNotifyPerson
        {
            UserId = pi.CreatedUserId.Trim(),
            UserName = pi.CreatedUserName,
            Source = ProcessCompletionNotifyPersonSource.Starter
        };
    }

    /// <summary>
    /// 办理人 ← 本实例 Completed、Approver、SignKind=User 的去重 SignId。
    /// </summary>
    protected virtual IReadOnlyList<ProcessCompletionNotifyPerson> ResolveHandlers(
        SQLBuilder kit,
        ProcessInstanceEntity pi)
    {
        if (kit == null || pi == null || string.IsNullOrWhiteSpace(pi.ProcessInstanceId))
            return Array.Empty<ProcessCompletionNotifyPerson>();

        var clip = kit.useClip();
        clip.from<TaskEntity>(out var t)
            .where(() => t.ProcessInstanceId, pi.ProcessInstanceId.Trim())
            .where(() => t.TaskState, (short)TaskStateEnum.Completed);
        var rows = clip.select(t).queryList() ?? new List<TaskEntity>();

        var result = new List<ProcessCompletionNotifyPerson>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            if (row == null)
                continue;
            if (!AssigneeRoleHelper.IsApprover(row.AssigneeRole))
                continue;
            if (!SignKindHelper.IsPerson(row.SignKind))
                continue;
            if (string.IsNullOrWhiteSpace(row.SignId))
                continue;
            var id = row.SignId.Trim();
            if (!seen.Add(id))
                continue;
            result.Add(new ProcessCompletionNotifyPerson
            {
                UserId = id,
                UserName = row.SignName,
                Source = ProcessCompletionNotifyPersonSource.Handler
            });
        }
        return result;
    }

    /// <summary>自定义收件人 ← Config.CustomUserIds（Name 可空）。</summary>
    protected virtual IReadOnlyList<ProcessCompletionNotifyPerson> ResolveCustom(
        ProcessCompletionNotifyConfig config)
    {
        if (config?.CustomUserIds == null || config.CustomUserIds.Count == 0)
            return Array.Empty<ProcessCompletionNotifyPerson>();

        return config.CustomUserIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => new ProcessCompletionNotifyPerson
            {
                UserId = id.Trim(),
                UserName = null,
                Source = ProcessCompletionNotifyPersonSource.Custom
            })
            .ToList();
    }

    /// <summary>同事务读流程定义 XML；失败返回 null（视为无办结通知配置）。</summary>
    protected virtual XmlDocument? TryLoadProcessXml(SQLBuilder kit, string? processId, string? version)
    {
        if (kit == null || string.IsNullOrWhiteSpace(processId))
            return null;

        try
        {
            var ver = string.IsNullOrWhiteSpace(version) ? "1" : version.Trim();
            var entity = Client.ManagerFactory.Processes.GetByVersion(
                kit, processId.Trim(), ver, throwException: false);
            if (entity == null || string.IsNullOrWhiteSpace(entity.XmlContent))
                return null;

            var doc = new XmlDocument();
            doc.LoadXml(entity.XmlContent);
            return doc;
        }
        catch (Exception ex)
        {
            Trace.TraceWarning(
                $"[sailflow.biz] {Name} TryLoadProcessXml failed process={processId} ver={version}: {ex.Message}");
            return null;
        }
    }

    static string? FirstNonEmpty(params string?[] values)
    {
        if (values == null)
            return null;
        foreach (var v in values)
        {
            if (!string.IsNullOrWhiteSpace(v))
                return v.Trim();
        }
        return null;
    }
}
