using mooSQL.data;
using SleveenAdmin.Foundation.Bootstrap;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Foundation.Options;
using SleveenAdmin.Oa.ExternalMail.DBLayer;
using SleveenAdmin.Oa.Mail.DBLayer;
using SleveenAdmin.Oa.Meeting.DBLayer;
using SleveenAdmin.Oa.Plan.DBLayer;
using SleveenAdmin.Oa.TaskDomain.DBLayer;

namespace SleveenAdmin.Oa.Hosting;

[Scoped]
public sealed class OaDbInitializer : IDbDomainInitializer
{
    public string Key => "oa";

    private static readonly Type[] EntityTypes =
    [
        typeof(OaMailEntity),
        typeof(OaMailAttachEntity),
        typeof(OaMailDeptAgentEntity),
        typeof(OaExtAccountEntity),
        typeof(OaExtMailEntity),
        typeof(OaExtAttachEntity),
        typeof(OaExtRecentEntity),
        typeof(OaTaskEntity),
        typeof(OaTaskAssigneeEntity),
        typeof(OaTaskReportEntity),
        typeof(OaTaskReplyEntity),
        typeof(OaTaskAttachEntity),
        typeof(OaMeetingRoomEntity),
        typeof(OaMeetingEntity),
        typeof(OaMeetingAttendeeEntity),
        typeof(OaMeetingReceiptEntity),
        typeof(OaMeetingAttendRecordEntity),
        typeof(OaMeetingAttachEntity),
        typeof(OaPlanEntity),
        typeof(OaPlanAttachEntity)
    ];

    private readonly DBInsCash _cash;

    public OaDbInitializer(DBInsCash cash) => _cash = cash;

    public Task<string> InitializeAsync(DbInitDomainOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        cancellationToken.ThrowIfCancellationRequested();
        if (!options.Enabled)
            return Task.FromResult("oa: skipped (disabled)");

        var db = _cash.getInstance(MooSqlSetup.DefaultPosition);
        DbTableInit.EnsureEntities(db, EntityTypes, options.Incremental);
        return Task.FromResult($"oa: tables ensured (incremental={options.Incremental})");
    }
}
