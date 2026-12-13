using mooSQL.data;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Oa.Mail.DBLayer;

namespace SleveenAdmin.Oa.Mail.Service;

[Scoped]
public sealed class OaMailService
{
    private readonly MooRepository<OaMailEntity> _mails;
    private readonly MooRepository<OaMailAttachEntity> _attaches;

    public OaMailService(
        MooRepository<OaMailEntity> mails,
        MooRepository<OaMailAttachEntity> attaches)
    {
        _mails = mails;
        _attaches = attaches;
    }

    public (List<OaMailEntity> Items, int Total) ListBox(
        string identity,
        int box,
        bool trash,
        int pageIndex,
        int pageSize,
        string? keyword = null,
        bool unreadOnly = false)
    {
        identity = identity.Trim();
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var clip = _mails.Db.useClip();
        clip.from<OaMailEntity>(out var m);

        if (trash)
        {
            // 收件侧垃圾箱 ∪ 发件侧垃圾箱
            var recv = _mails.Db.useClip().from<OaMailEntity>(out var r)
                .where(() => r.Receiver, identity).where(() => r.IsDustbin, 1)
                .orderByDesc(() => r.SendTime).orderByDesc(() => r.CreateTime)
                .select(r).queryList()?.ToList() ?? [];
            var send = _mails.Db.useClip().from<OaMailEntity>(out var s)
                .where(() => s.Sender, identity).where(() => s.IsSenderDustbin, 1)
                .orderByDesc(() => s.SendTime).orderByDesc(() => s.CreateTime)
                .select(s).queryList()?.ToList() ?? [];
            var merged = recv.Concat(send)
                .GroupBy(x => x.Id)
                .Select(g => g.First())
                .OrderByDescending(x => x.SendTime ?? x.CreateTime)
                .ToList();
            if (!string.IsNullOrWhiteSpace(keyword))
                merged = merged.Where(x => (x.Title ?? "").Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (unreadOnly)
                merged = merged.Where(x => x.IsRead == 0).ToList();
            var tTotal = merged.Count;
            return (merged.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList(), tTotal);
        }
        else if (box == OaMailBoxes.Inbox)
        {
            clip.where(() => m.Receiver, identity)
                .where(() => m.Box, OaMailBoxes.Inbox)
                .where(() => m.IsDustbin, 0);
        }
        else if (box == OaMailBoxes.Outbox)
        {
            clip.where(() => m.Sender, identity)
                .where(() => m.Box, OaMailBoxes.Outbox)
                .where(() => m.IsSenderDustbin, 0)
                .where(() => m.IsSent, 1);
        }
        else
        {
            clip.where(() => m.Sender, identity)
                .where(() => m.Box, OaMailBoxes.Draft)
                .where(() => m.IsSent, 0)
                .where(() => m.IsSenderDustbin, 0);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
            clip.whereLike(() => m.Title, $"%{keyword.Trim()}%");
        if (unreadOnly)
            clip.where(() => m.IsRead, 0);

        clip.orderByDesc(() => m.SendTime).orderByDesc(() => m.CreateTime);
        var all = clip.select(m).queryList()?.ToList() ?? [];
        var total = all.Count;
        var items = all.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList();
        return (items, total);
    }

    public OaMailEntity? Get(Guid id) => _mails.Repo.GetById(id);

    public OaMailEntity Send(OaMailSendInput input, string sender, string? senderName)
    {
        if (string.IsNullOrWhiteSpace(input.Title))
            throw new ArgumentException("主题不能为空");
        var tos = SplitAccounts(input.ReceiversTo);
        if (tos.Count == 0)
            throw new ArgumentException("收件人不能为空");

        var now = DateTime.Now;
        var outId = Guid.CreateVersion7();
        var outbox = new OaMailEntity
        {
            Id = outId,
            ThreadId = outId,
            Title = input.Title.Trim(),
            Content = input.Content,
            Sender = sender,
            SenderName = senderName,
            ReceiversTo = string.Join(",", tos),
            ReceiversCc = JoinOptional(input.ReceiversCc),
            ReceiversBcc = JoinOptional(input.ReceiversBcc),
            Box = OaMailBoxes.Outbox,
            IsRead = 1,
            IsSent = 1,
            MsgLevel = input.MsgLevel,
            ReceiptState = input.ReceiptState,
            SendTime = now,
            CreateTime = now,
            ParentId = input.ParentId
        };
        _mails.Repo.Insert(outbox);
        BindAttaches(outId, input.AttachFileIds);

        foreach (var to in tos.Concat(SplitAccounts(input.ReceiversCc)).Concat(SplitAccounts(input.ReceiversBcc)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var inbox = new OaMailEntity
            {
                Id = Guid.CreateVersion7(),
                ThreadId = outId,
                Title = outbox.Title,
                Content = outbox.Content,
                Sender = sender,
                SenderName = senderName,
                Receiver = to,
                ReceiverName = to,
                ReceiversTo = outbox.ReceiversTo,
                ReceiversCc = outbox.ReceiversCc,
                ReceiversBcc = outbox.ReceiversBcc,
                Box = OaMailBoxes.Inbox,
                IsRead = 0,
                IsSent = 1,
                MsgLevel = outbox.MsgLevel,
                ReceiptState = outbox.ReceiptState,
                SendTime = now,
                CreateTime = now,
                ParentId = input.ParentId
            };
            _mails.Repo.Insert(inbox);
            BindAttaches(inbox.Id, input.AttachFileIds);
        }

        if (input.DraftId is Guid draftId && draftId != Guid.Empty)
        {
            var draft = _mails.Repo.GetById(draftId);
            if (draft != null && draft.Sender == sender && draft.Box == OaMailBoxes.Draft)
                _mails.Repo.Delete(draft);
        }

        return outbox;
    }

    public OaMailEntity SaveDraft(OaMailSendInput input, string sender, string? senderName)
    {
        var now = DateTime.Now;
        OaMailEntity row;
        if (input.DraftId is Guid id && id != Guid.Empty)
        {
            row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("草稿不存在");
            if (row.Sender != sender || row.Box != OaMailBoxes.Draft)
                throw new UnauthorizedAccessException("无权编辑该草稿");
            row.Title = input.Title?.Trim() ?? "";
            row.Content = input.Content;
            row.ReceiversTo = JoinOptional(input.ReceiversTo);
            row.ReceiversCc = JoinOptional(input.ReceiversCc);
            row.ReceiversBcc = JoinOptional(input.ReceiversBcc);
            row.MsgLevel = input.MsgLevel;
            row.ReceiptState = input.ReceiptState;
            row.SenderName = senderName;
            _mails.Repo.Update(row);
            ClearAttaches(row.Id);
            BindAttaches(row.Id, input.AttachFileIds);
            return row;
        }

        row = new OaMailEntity
        {
            Id = Guid.CreateVersion7(),
            Title = input.Title?.Trim() ?? "",
            Content = input.Content,
            Sender = sender,
            SenderName = senderName,
            ReceiversTo = JoinOptional(input.ReceiversTo),
            ReceiversCc = JoinOptional(input.ReceiversCc),
            ReceiversBcc = JoinOptional(input.ReceiversBcc),
            Box = OaMailBoxes.Draft,
            IsSent = 0,
            MsgLevel = input.MsgLevel,
            ReceiptState = input.ReceiptState,
            CreateTime = now
        };
        _mails.Repo.Insert(row);
        BindAttaches(row.Id, input.AttachFileIds);
        return row;
    }

    public void SetReaded(Guid id, string identity, int isRead)
    {
        var row = RequireOwned(id, identity, asReceiver: true);
        row.IsRead = isRead == 0 ? 0 : 1;
        _mails.Repo.Update(row);
    }

    public object FolderStats(string identity)
    {
        identity = identity.Trim();
        var inbox = _mails.Db.useClip().from<OaMailEntity>(out var i)
            .where(() => i.Receiver, identity)
            .where(() => i.Box, OaMailBoxes.Inbox)
            .where(() => i.IsDustbin, 0)
            .select(i).queryList()?.ToList() ?? [];
        var outbox = _mails.Db.useClip().from<OaMailEntity>(out var o)
            .where(() => o.Sender, identity)
            .where(() => o.Box, OaMailBoxes.Outbox)
            .where(() => o.IsSenderDustbin, 0)
            .where(() => o.IsSent, 1)
            .select(o).queryList()?.ToList() ?? [];
        var draft = _mails.Db.useClip().from<OaMailEntity>(out var d)
            .where(() => d.Sender, identity)
            .where(() => d.Box, OaMailBoxes.Draft)
            .where(() => d.IsSent, 0)
            .where(() => d.IsSenderDustbin, 0)
            .select(d).queryList()?.ToList() ?? [];
        var trashRecv = _mails.Db.useClip().from<OaMailEntity>(out var tr)
            .where(() => tr.Receiver, identity).where(() => tr.IsDustbin, 1)
            .select(tr).queryList()?.ToList() ?? [];
        var trashSend = _mails.Db.useClip().from<OaMailEntity>(out var ts)
            .where(() => ts.Sender, identity).where(() => ts.IsSenderDustbin, 1)
            .select(ts).queryList()?.ToList() ?? [];
        var trashCount = trashRecv.Concat(trashSend).GroupBy(x => x.Id).Count();
        return new
        {
            inboxTotal = inbox.Count,
            inboxUnread = inbox.Count(x => x.IsRead == 0),
            outboxTotal = outbox.Count,
            draftTotal = draft.Count,
            trashTotal = trashCount
        };
    }

    public int MarkAllRead(string identity, string folder)
    {
        identity = identity.Trim();
        folder = (folder ?? "inbox").Trim().ToLowerInvariant();
        if (folder is not ("inbox" or "trash"))
            throw new ArgumentException("仅收件箱/垃圾箱支持全部已读");

        List<OaMailEntity> list;
        if (folder == "trash")
        {
            list = _mails.Db.useClip().from<OaMailEntity>(out var r)
                .where(() => r.Receiver, identity).where(() => r.IsDustbin, 1)
                .select(r).queryList()?.ToList() ?? [];
        }
        else
        {
            list = _mails.Db.useClip().from<OaMailEntity>(out var r)
                .where(() => r.Receiver, identity)
                .where(() => r.Box, OaMailBoxes.Inbox)
                .where(() => r.IsDustbin, 0)
                .select(r).queryList()?.ToList() ?? [];
        }

        var n = 0;
        foreach (var row in list.Where(x => x.IsRead == 0))
        {
            row.IsRead = 1;
            _mails.Repo.Update(row);
            n++;
        }
        return n;
    }

    /// <summary>移动到系统箱：inbox / outbox / draft / trash。</summary>
    public void MoveTo(Guid id, string identity, string target)
    {
        identity = identity.Trim();
        target = (target ?? "").Trim().ToLowerInvariant();
        var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        var asRecv = string.Equals(row.Receiver, identity, StringComparison.OrdinalIgnoreCase);
        var asSend = string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase);
        if (!asRecv && !asSend)
            throw new UnauthorizedAccessException("无权操作该邮件");

        switch (target)
        {
            case "trash":
                ToTrash(id, identity);
                return;
            case "inbox":
                if (!asRecv)
                    throw new InvalidOperationException("仅收件侧可移回收件箱");
                row.IsDustbin = 0;
                row.Box = OaMailBoxes.Inbox;
                _mails.Repo.Update(row);
                return;
            case "outbox":
                if (!asSend)
                    throw new InvalidOperationException("仅发件侧可移到已发送");
                row.IsSenderDustbin = 0;
                row.Box = OaMailBoxes.Outbox;
                row.IsSent = 1;
                _mails.Repo.Update(row);
                return;
            case "draft":
                if (!asSend)
                    throw new InvalidOperationException("仅发件侧可移到草稿箱");
                row.IsSenderDustbin = 0;
                row.Box = OaMailBoxes.Draft;
                row.IsSent = 0;
                _mails.Repo.Update(row);
                return;
            default:
                throw new ArgumentException("不支持的目标箱：" + target);
        }
    }

    public (List<OaMailAttachQueryRow> Items, int Total) QueryAttach(string identity, string? keyword, int pageIndex, int pageSize)
    {
        identity = identity.Trim();
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var kw = keyword?.Trim() ?? "";

        var owned = _mails.Db.useClip().from<OaMailEntity>(out var m)
            .select(m).queryList()?
            .Where(x =>
                string.Equals(x.Receiver, identity, StringComparison.OrdinalIgnoreCase)
                || string.Equals(x.Sender, identity, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(x => x.Id) ?? new Dictionary<Guid, OaMailEntity>();

        if (owned.Count == 0) return ([], 0);

        var attaches = _attaches.Db.useClip().from<OaMailAttachEntity>(out var a)
            .orderByDesc(() => a.CreateTime)
            .select(a).queryList()?.ToList() ?? [];

        var rows = new List<OaMailAttachQueryRow>();
        foreach (var att in attaches)
        {
            if (!owned.TryGetValue(att.MailId, out var mail)) continue;
            if (!string.IsNullOrEmpty(kw))
            {
                var hitName = (att.Name ?? "").Contains(kw, StringComparison.OrdinalIgnoreCase);
                var hitTitle = (mail.Title ?? "").Contains(kw, StringComparison.OrdinalIgnoreCase);
                if (!hitName && !hitTitle) continue;
            }
            rows.Add(new OaMailAttachQueryRow
            {
                AttachId = att.Id,
                MailId = att.MailId,
                Name = att.Name,
                FileSize = att.FileSize,
                FileId = att.FileId,
                Title = mail.Title,
                Sender = mail.SenderName ?? mail.Sender,
                SendTime = mail.SendTime ?? mail.CreateTime
            });
        }

        var total = rows.Count;
        return (rows.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList(), total);
    }

    public void ToTrash(Guid id, string identity)
    {
        var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        if (string.Equals(row.Receiver, identity, StringComparison.OrdinalIgnoreCase))
        {
            row.IsDustbin = 1;
            _mails.Repo.Update(row);
            return;
        }
        if (string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase))
        {
            row.IsSenderDustbin = 1;
            _mails.Repo.Update(row);
            return;
        }
        throw new UnauthorizedAccessException("无权操作该邮件");
    }

    public void Restore(Guid id, string identity)
    {
        var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        if (string.Equals(row.Receiver, identity, StringComparison.OrdinalIgnoreCase) && row.IsDustbin == 1)
        {
            row.IsDustbin = 0;
            _mails.Repo.Update(row);
            return;
        }
        if (string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase) && row.IsSenderDustbin == 1)
        {
            row.IsSenderDustbin = 0;
            _mails.Repo.Update(row);
            return;
        }
        throw new UnauthorizedAccessException("无权恢复该邮件");
    }

    public void Purge(Guid id, string identity)
    {
        var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        var ok = (string.Equals(row.Receiver, identity, StringComparison.OrdinalIgnoreCase) && row.IsDustbin == 1)
                 || (string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase) && row.IsSenderDustbin == 1)
                 || (string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase) && row.Box == OaMailBoxes.Draft);
        if (!ok) throw new UnauthorizedAccessException("无权删除该邮件");
        ClearAttaches(id);
        _mails.Repo.Delete(row);
    }

    public void Recall(Guid id, string identity)
    {
        var outbox = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        if (!string.Equals(outbox.Sender, identity, StringComparison.OrdinalIgnoreCase) || outbox.Box != OaMailBoxes.Outbox)
            throw new UnauthorizedAccessException("仅发件人可撤回已发邮件");

        var clip = _mails.Db.useClip();
        clip.from<OaMailEntity>(out var m)
            .where(() => m.ThreadId, outbox.ThreadId ?? outbox.Id)
            .where(() => m.Box, OaMailBoxes.Inbox);
        var copies = clip.select(m).queryList()?.ToList() ?? [];
        if (copies.Any(c => c.IsRead == 1))
            throw new InvalidOperationException("对方已读，无法撤回");

        foreach (var c in copies)
            _mails.Repo.Delete(c);

        outbox.Recalled = 1;
        outbox.Title = $"[已撤回] {outbox.Title}";
        _mails.Repo.Update(outbox);
    }

    public List<OaMailAttachEntity> ListAttach(Guid mailId) =>
        _attaches.Db.useClip().from<OaMailAttachEntity>(out var a)
            .where(() => a.MailId, mailId)
            .orderBy(() => a.OrderNo)
            .select(a).queryList()?.ToList() ?? [];

    public void RemoveAttach(Guid attachId, string identity)
    {
        var att = _attaches.Repo.GetById(attachId) ?? throw new InvalidOperationException("附件不存在");
        _ = RequireOwned(att.MailId, identity, asReceiver: false, asSender: true);
        _attaches.Repo.Delete(att);
    }

    private OaMailEntity RequireOwned(Guid id, string identity, bool asReceiver = false, bool asSender = false)
    {
        var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        if (asReceiver && string.Equals(row.Receiver, identity, StringComparison.OrdinalIgnoreCase))
            return row;
        if (asSender && string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase))
            return row;
        if (!asReceiver && !asSender &&
            (string.Equals(row.Receiver, identity, StringComparison.OrdinalIgnoreCase)
             || string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase)))
            return row;
        if (asReceiver || asSender)
            throw new UnauthorizedAccessException("无权操作该邮件");
        throw new UnauthorizedAccessException("无权查看该邮件");
    }

    private void BindAttaches(Guid mailId, IReadOnlyList<OaMailAttachInput>? files)
    {
        if (files == null || files.Count == 0) return;
        var i = 0;
        foreach (var f in files)
        {
            _attaches.Repo.Insert(new OaMailAttachEntity
            {
                Id = Guid.CreateVersion7(),
                MailId = mailId,
                FileId = f.FileId,
                Name = f.Name ?? "",
                FileSize = f.FileSize,
                OrderNo = ++i,
                CreateTime = DateTime.Now
            });
        }
    }

    private void ClearAttaches(Guid mailId)
    {
        foreach (var a in ListAttach(mailId))
            _attaches.Repo.Delete(a);
    }

    private static List<string> SplitAccounts(string? raw) =>
        (raw ?? "")
        .Split([',', ';', '，', '；', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(s => s.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToList();

    private static string? JoinOptional(string? raw)
    {
        var list = SplitAccounts(raw);
        return list.Count == 0 ? null : string.Join(",", list);
    }
}

public class OaMailSendInput
{
    public Guid? DraftId { get; set; }
    public Guid? ParentId { get; set; }
    public string? Title { get; set; }
    public string? Content { get; set; }
    public string? ReceiversTo { get; set; }
    public string? ReceiversCc { get; set; }
    public string? ReceiversBcc { get; set; }
    public int MsgLevel { get; set; }
    public int ReceiptState { get; set; }
    public List<OaMailAttachInput>? AttachFileIds { get; set; }
}

public sealed class OaMailAttachInput
{
    public Guid? FileId { get; set; }
    public string? Name { get; set; }
    public long FileSize { get; set; }
}

public sealed class OaMailAttachQueryRow
{
    public Guid AttachId { get; set; }
    public Guid MailId { get; set; }
    public string Name { get; set; } = "";
    public long FileSize { get; set; }
    public Guid? FileId { get; set; }
    public string? Title { get; set; }
    public string? Sender { get; set; }
    public DateTime? SendTime { get; set; }
}
