using mooSQL.data;
using mooSQL.data.model;
using sailflow.data;
using sailflow.hosting;
using sailflow.hub.Form;
using sailflow.hub.Logging;

namespace sailflow.scenario.engine;

static class ScenarioSchema
{
    public static void EnsureCoreTables(SailClient client)
    {
        var kit = client.UseRunSQL();
        kit.useDBInit()
            .upsertMode()
            .columnTypeByTag("sail.id", DataFam.Guid)
            .columnTypeByTag("sail.text", DataFam.Text)
            .createTable<ProcessEntity>()
            .createTable<ProcessInstanceEntity>()
            .createTable<ActivityInstanceEntity>()
            .createTable<TaskEntity>()
            .createTable<TrackEntity>()
            .createTable<VariableEntity>()
            .createTable<ProcessVariableEntity>()
            .createTable<LogEntity>()
            .createTable<JobInfoEntity>()
            .createTable<RuleSetEntity>()
            .createTable<JobLogEntity>()
            .createTable<HookOutboxEntity>()
            .createTable<SignalConsumeEntity>()
            .createTable<FormEntity>()
            .createTable<FieldActivityEditEntity>()
            .createTable<SailProcessCopytoEntity>()
            .createTable<FissionItemEntity>()
            .createTable<FissionCohortEntity>()
            .createTable<FissionDecisionEntity>();
    }
}
