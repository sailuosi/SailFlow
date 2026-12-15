using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.Bootstrap;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>请假样例 CRUD + 状态回写。缺表请到 /dev/dbinit.html 执行 sail 域。</summary>
[Scoped]
public class SailLeaveService
{
    private readonly SailClient _sail;

    public SailLeaveService(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    public SailLeaveEntity Insert(SailLeaveEntity row)
    {
        try
        {
            if (!SailId.HasValue(row.Id))
                row.Id = SailId.New();
            row.CreatedAt ??= DateTime.Now;
            if (row.Status <= 0) row.Status = SailLeaveStatus.Running;
            _sail.UseRunSQL().useRepo<SailLeaveEntity>().Insert(row);
            return row;
        }
        catch (Exception ex) when (LooksLikeMissingTable(ex))
        {
            throw DbInitHint.ExceptionForDomain("sail");
        }
    }

    public void Update(SailLeaveEntity row)
    {
        try
        {
            _sail.UseRunSQL().useRepo<SailLeaveEntity>().Update(row);
        }
        catch (Exception ex) when (LooksLikeMissingTable(ex))
        {
            throw DbInitHint.ExceptionForDomain("sail");
        }
    }

    public SailLeaveEntity? Get(string id, SQLBuilder? kit = null)
    {
        try
        {
            var gid = SailId.Parse(id);
            if (gid is null) return null;
            return Sql(kit).useRepo<SailLeaveEntity>().GetById(gid);
        }
        catch (Exception ex) when (LooksLikeMissingTable(ex))
        {
            throw DbInitHint.ExceptionForDomain("sail");
        }
    }

    public List<SailLeaveEntity> ListByUser(string? userId, int limit = 100)
    {
        try
        {
            var clip = _sail.UseRunSQL().useClip();
            clip.from<SailLeaveEntity>(out var t);
            clip.whereIf(!string.IsNullOrWhiteSpace(userId), () => t.UserId, userId);
            clip.orderByDesc(() => t.CreatedAt);
            return clip.select(t).queryList().Take(Math.Max(1, limit)).ToList();
        }
        catch (Exception ex) when (LooksLikeMissingTable(ex))
        {
            throw DbInitHint.ExceptionForDomain("sail");
        }
    }

    /// <param name="kit">Sync Hook 同事务 kit；非空时走 kit，避免与主流转事务死锁。</param>
    public int ApplyStatusByBizPK(string bizPK, int status, SQLBuilder? kit = null)
    {
        if (string.IsNullOrWhiteSpace(bizPK)) return 0;
        var row = Get(bizPK, kit);
        if (row == null) return 0;
        if (row.Status == status) return 0;
        row.Status = status;
        try
        {
            Sql(kit).useRepo<SailLeaveEntity>().Update(row);
        }
        catch (Exception ex) when (LooksLikeMissingTable(ex))
        {
            throw DbInitHint.ExceptionForDomain("sail");
        }
        return 1;
    }

    SQLBuilder Sql(SQLBuilder? kit) => kit ?? _sail.UseRunSQL();

    static bool LooksLikeMissingTable(Exception ex)
    {
        var msg = ex.Message ?? "";
        return msg.Contains("no such table", StringComparison.OrdinalIgnoreCase)
            || msg.Contains("Invalid object name", StringComparison.OrdinalIgnoreCase)
            || msg.Contains("does not exist", StringComparison.OrdinalIgnoreCase);
    }
}
