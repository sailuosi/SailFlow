using mooSQL.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.Sailflow.Biz.Crm;

[Scoped]
public sealed class CrmFunnelService(SailClient sail)
{
    public List<CrmLeadEntity> ListLeads(int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<CrmLeadEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new();
    }

    public CrmLeadEntity? GetLead(string id)
    {
        if (!Guid.TryParse(id, out var gid)) return null;
        return sail.UseRunSQL().useRepo<CrmLeadEntity>().GetById(gid);
    }

    public CrmLeadEntity SaveLead(CrmLeadEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<CrmLeadEntity>();
        if (row.LeadId == null || row.LeadId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public CrmAccountEntity? ConvertLead(string leadId, string ownerId, string ownerName)
    {
        var lead = GetLead(leadId);
        if (lead == null || lead.Converted) return null;

        var account = SaveAccount(new CrmAccountEntity
        {
            AccountName = string.IsNullOrWhiteSpace(lead.LeadName) ? "未命名客户" : lead.LeadName,
            OwnerId = string.IsNullOrWhiteSpace(ownerId) ? lead.OwnerId : ownerId,
            OwnerName = string.IsNullOrWhiteSpace(ownerName) ? lead.OwnerName : ownerName,
            Remark = lead.Remark,
            InPool = false
        });

        if (!string.IsNullOrWhiteSpace(lead.Mobile) || !string.IsNullOrWhiteSpace(lead.LeadName))
        {
            SaveContact(new CrmContactEntity
            {
                AccountId = account.AccountId,
                ContactName = string.IsNullOrWhiteSpace(lead.LeadName) ? lead.Mobile : lead.LeadName,
                Mobile = lead.Mobile,
                OwnerId = account.OwnerId
            });
        }

        lead.Converted = true;
        lead.AccountId = account.AccountId;
        sail.UseRunSQL().useRepo<CrmLeadEntity>().Update(lead);
        return account;
    }

    public List<CrmAccountEntity> ListAccounts(int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<CrmAccountEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new();
    }

    public CrmAccountEntity? GetAccount(Guid id)
        => sail.UseRunSQL().useRepo<CrmAccountEntity>().GetById(id);

    public CrmAccountEntity SaveAccount(CrmAccountEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<CrmAccountEntity>();
        if (row.AccountId == null || row.AccountId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public CrmAccountEntity? ClaimPool(string accountId, string ownerId, string ownerName)
    {
        if (!Guid.TryParse(accountId, out var gid)) return null;
        var row = GetAccount(gid);
        if (row == null || !row.InPool) return null;
        row.InPool = false;
        row.OwnerId = ownerId;
        row.OwnerName = ownerName;
        return SaveAccount(row);
    }

    public CrmAccountEntity? ReleasePool(string accountId)
    {
        if (!Guid.TryParse(accountId, out var gid)) return null;
        var row = GetAccount(gid);
        if (row == null) return null;
        row.InPool = true;
        row.OwnerId = "";
        row.OwnerName = "";
        return SaveAccount(row);
    }

    public List<CrmContactEntity> ListContacts(int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<CrmContactEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new();
    }

    public CrmContactEntity SaveContact(CrmContactEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<CrmContactEntity>();
        if (row.ContactId == null || row.ContactId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public List<CrmOppEntity> ListOpps(int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<CrmOppEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new();
    }

    public CrmOppEntity SaveOpp(CrmOppEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<CrmOppEntity>();
        if (row.OppId == null || row.OppId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            if (string.IsNullOrWhiteSpace(row.StageName))
                row.StageName = "初步接洽";
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public List<CrmOppStageEntity> ListStages()
    {
        EnsureStages();
        var clip = sail.UseRunSQL().useClip();
        clip.from<CrmOppStageEntity>(out var t).orderByDesc(() => t.SortNo);
        var rows = clip.select(t).top(50).queryList()?.ToList() ?? new();
        rows.Sort((a, b) => a.SortNo.CompareTo(b.SortNo));
        return rows;
    }

    public CrmOppStageEntity SaveStage(CrmOppStageEntity row)
    {
        row.CreatedAt ??= DateTime.Now;
        var repo = sail.UseRunSQL().useRepo<CrmOppStageEntity>();
        if (row.StageId == null || row.StageId == Guid.Empty)
            repo.Insert(row);
        else
            repo.Update(row);
        return row;
    }

    public void EnsureStages()
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<CrmOppStageEntity>(out var t);
        var existing = clip.select(t).top(1).queryList()?.ToList() ?? new();
        if (existing.Count > 0) return;
        (string Name, int Sort, int Win)[] seed =
        [
            ("初步接洽", 1, 10),
            ("需求确认", 2, 30),
            ("方案报价", 3, 50),
            ("商务谈判", 4, 70),
            ("赢单", 5, 100),
            ("输单", 6, 0)
        ];
        foreach (var (name, sort, win) in seed)
            SaveStage(new CrmOppStageEntity { StageName = name, SortNo = sort, WinPct = win });
    }

    public List<CrmSkuEntity> ListSkus(int limit = 200)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<CrmSkuEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new();
    }

    public CrmSkuEntity SaveSku(CrmSkuEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<CrmSkuEntity>();
        if (row.SkuId == null || row.SkuId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            if (string.IsNullOrWhiteSpace(row.SkuCode))
                row.SkuCode = "SKU" + DateTime.Now.ToString("HHmmss");
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public List<CrmFollowEntity> ListFollows(string? bizId, int limit = 200)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<CrmFollowEntity>(out var t);
        if (Guid.TryParse(bizId, out var gid))
            clip.where(() => t.BizId, gid);
        clip.orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new();
    }

    public CrmFollowEntity SaveFollow(CrmFollowEntity row)
    {
        row.CreatedAt ??= DateTime.Now;
        var repo = sail.UseRunSQL().useRepo<CrmFollowEntity>();
        if (row.FollowId == null || row.FollowId == Guid.Empty)
            repo.Insert(row);
        else
            repo.Update(row);
        return row;
    }

    public object ListStats()
    {
        var accounts = ListAccounts(500);
        return new
        {
            leads = ListLeads(500).Count,
            accounts = accounts.Count,
            inPool = accounts.Count(a => a.InPool),
            contacts = ListContacts(500).Count,
            opps = ListOpps(500).Count,
            skus = ListSkus(500).Count,
            follows = ListFollows(null, 500).Count,
            stages = ListStages().Count
        };
    }
}
