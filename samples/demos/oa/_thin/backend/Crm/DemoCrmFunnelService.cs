using System.Linq;
using mooSQL.data;
using sailflow.hosting;

namespace sailflow.demo.oa.Crm;

public sealed class DemoCrmFunnelService(SailClient sail)
{
    public List<DemoCrmLeadEntity> ListLeads(int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<DemoCrmLeadEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new();
    }

    public DemoCrmLeadEntity SaveLead(DemoCrmLeadEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<DemoCrmLeadEntity>();
        if (row.LeadId == null || row.LeadId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public List<DemoCrmAccountEntity> ListAccounts(int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<DemoCrmAccountEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new();
    }

    public DemoCrmAccountEntity? GetAccount(Guid id)
        => sail.UseRunSQL().useRepo<DemoCrmAccountEntity>().GetById(id);

    public DemoCrmAccountEntity SaveAccount(DemoCrmAccountEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<DemoCrmAccountEntity>();
        if (row.AccountId == null || row.AccountId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public List<DemoCrmContactEntity> ListContacts(int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<DemoCrmContactEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new();
    }

    public DemoCrmContactEntity SaveContact(DemoCrmContactEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<DemoCrmContactEntity>();
        if (row.ContactId == null || row.ContactId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public List<DemoCrmOppEntity> ListOpps(int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<DemoCrmOppEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new();
    }

    public DemoCrmOppEntity SaveOpp(DemoCrmOppEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<DemoCrmOppEntity>();
        if (row.OppId == null || row.OppId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }
}
