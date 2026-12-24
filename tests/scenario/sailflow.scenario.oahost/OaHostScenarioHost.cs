using System.Globalization;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.scenario.core.Abstractions;
using sailflow.scenario.core.Model;
using sailflow.scenario.core.Pipeline;
using sailflow.scenario.engine;
using SleveenAdmin.Sailflow.Assignee;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Hosting;
using SleveenAdmin.Sailflow.Timeout;
using SleveenAdmin.Sailflow.Utility;

namespace sailflow.scenario.oahost;

/// <summary>OA 宿主套件：委托 Filter、超时打戳、自动过 Hook；不启动 JobWorker 循环。</summary>
public sealed class OaHostScenarioHost : EngineScenarioHost
{
    public OaHostScenarioHost()
    {
        ConfigureBuilderExtra = builder =>
        {
            builder.UseNodePolicyTimeoutStamp();
            builder.UseNodePolicyAutoApproveHook();
        };
        OnClientReady = client =>
        {
            EnsureSurrogateTable(client);
            client.UseSleveenNodePolicyAssignee();
        };
        OnScenarioBegin = ClearSurrogates;
    }

    public override void ExecuteStep(ScenarioStep step, StepOverrides? overrides, RunContext ctx)
    {
        var verb = step.Verb.Trim();
        switch (verb.ToLowerInvariant())
        {
            case "seedsurrogate":
                ExecuteSeedSurrogate(step, ctx);
                return;
            case "forcedue":
                ExecuteForceDue(ctx);
                return;
            case "runhostjobs":
                ExecuteRunHostJobs();
                return;
            default:
                base.ExecuteStep(step, overrides, ctx);
                return;
        }
    }

    void ExecuteSeedSurrogate(ScenarioStep step, RunContext ctx)
    {
        var grantor = ResolveActorRef(ctx, TryGetArg(step, "grantor") ?? TryGetArg(step, "grantorActor"));
        var agent = ResolveActorRef(ctx, TryGetArg(step, "agent") ?? TryGetArg(step, "agentActor"));
        var now = DateTime.UtcNow;
        var row = new SailSurrogateEntity
        {
            Id = SailId.New(),
            GrantorId = grantor.UserId,
            GrantorName = grantor.UserName ?? grantor.UserId,
            AgentId = agent.UserId,
            AgentName = agent.UserName ?? agent.UserId,
            Enabled = 1,
            Weight = 1m,
            StartAt = ParseUtc(TryGetArg(step, "startAt")),
            EndAt = ParseUtc(TryGetArg(step, "endAt")),
            CreatedAt = now,
            UpdatedAt = now
        };
        Client.UseRunSQL().useRepo<SailSurrogateEntity>().Insert(row);
        ctx.LogLines.Add($"step:seedSurrogate grantor={row.GrantorId} agent={row.AgentId}");
    }

    void ExecuteForceDue(RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            throw new InvalidOperationException("forceDue requires a started process instance.");

        var kit = Client.UseRunSQL();
        var clip = kit.useClip();
        clip.from<TaskEntity>(out var t);
        clip.where(() => t.ProcessInstanceId, ctx.ProcessInstanceId);
        clip.where(() => t.TaskState, (short)TaskStateEnum.Waiting);
        var tasks = (clip.select(t).queryList() ?? new List<TaskEntity>()).ToList();
        if (tasks.Count == 0)
            throw new InvalidOperationException("forceDue: no waiting tasks on current instance.");

        var due = DateTime.UtcNow.AddMinutes(-1);
        var repo = kit.useRepo<TaskEntity>();
        foreach (var task in tasks)
        {
            task.DueAt = due;
            repo.Update(task);
        }

        ctx.LogLines.Add($"step:forceDue count={tasks.Count}");
    }

    void ExecuteRunHostJobs()
    {
        SailNodePolicyJobRunner.TickOnce(Client, Wf);
    }

    void ClearSurrogates()
    {
        try
        {
            var kit = Client.UseRunSQL();
            var clip = kit.useClip();
            clip.from<SailSurrogateEntity>(out var s);
            var rows = clip.select(s).queryList() ?? new List<SailSurrogateEntity>();
            var repo = kit.useRepo<SailSurrogateEntity>();
            foreach (var row in rows)
                repo.Delete(row);
        }
        catch
        {
            /* 表尚未建时忽略 */
        }
    }

    static void EnsureSurrogateTable(SailClient client)
    {
        var kit = client.UseRunSQL();
        SailHostSchemaInitializer.UseSailColumnTypes(kit.useDBInit().upsertMode(), kit)
            .createTable<SailSurrogateEntity>();
    }

    static ScenarioActor ResolveActorRef(RunContext ctx, string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("seedSurrogate requires args.grantor and args.agent.");
        if (ctx.ActorMap.TryGetValue(key, out var actor))
            return actor;
        return new ScenarioActor { UserId = key.Trim(), UserName = key.Trim() };
    }

    static DateTime? ParseUtc(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        if (DateTime.TryParse(
                raw.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out var dt))
            return dt;
        throw new InvalidOperationException($"seedSurrogate datetime invalid: {raw}");
    }
}
