using System.Xml;
using Microsoft.Extensions.Configuration;
using mooSQL.config;
using mooSQL.data;
using sailflow.biz.Hosting;
using sailflow.data;
using sailflow.factory;
using sailflow.hosting;
using sailflow.hub.Form;
using sailflow.hub.Hosting;
using sailflow.result;
using sailflow.scenario.core.Abstractions;
using sailflow.scenario.core.Model;
using sailflow.scenario.core.Pipeline;
using sailflow.service;
using sailflow.utils;

namespace sailflow.scenario.engine;

/// <summary>引擎套件 Host：进程级单例 SailClient + 共用 SQLite。</summary>
public sealed class EngineScenarioHost : IScenarioHost
{
    static readonly object Gate = new();
    static SailClient? SharedClient;
    static ScenarioResourceService? SharedResource;
    static string? SharedDbPath;

    SailClient Client => SharedClient
        ?? throw new InvalidOperationException("Call EnsureEnvironment first.");

    ScenarioResourceService Resource => SharedResource
        ?? throw new InvalidOperationException("Call EnsureEnvironment first.");

    IWorkflowService Wf => new WorkflowService(Client);

    public void EnsureEnvironment(string dbPath)
    {
        var full = Path.GetFullPath(dbPath);
        lock (Gate)
        {
            if (SharedClient is not null)
            {
                if (!string.Equals(SharedDbPath, full, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"SailClient already bound to '{SharedDbPath}', cannot switch to '{full}' in the same process.");
                }
                return;
            }

            var dir = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var positions = new List<DBPosition>
            {
                new()
                {
                    Position = 0,
                    Name = "scenario",
                    DbType = "SQLITE",
                    ConnectString = "Data Source=" + full
                }
            };
            var cash = new DBClientBuilder().useDataBase(positions).doBuild();
            var db = cash.getInstance(0);
            var configuration = new ConfigurationBuilder().Build();
            var resource = new ScenarioResourceService();

            var client = SailConfigBizExtensions.CreateBuilder(configuration)
                .UseDatabase(db)
                .UseBizAssignees()
                .ConfigureServices(s =>
                {
                    s.UseForm();
                    s.UseResource(resource);
                    s.AddFeature(new SailFeatureDescriptor
                    {
                        Name = "Scenario.Schema",
                        Phase = SailFeaturePhase.PostBuild,
                        Order = 900,
                        DependsOn = new[] { SailFeatureNames.Database },
                        PostBuild = (c, _) => ScenarioSchema.EnsureCoreTables(c)
                    });
                })
                .Build();

            SharedClient = client;
            SharedResource = resource;
            SharedDbPath = full;
        }
    }

    public void EnsureProcess(ScenarioPackage package)
    {
        var xml = File.ReadAllText(package.ResolvedProcessFile);
        var meta = ReadProcessMeta(xml);
        var processId = string.IsNullOrWhiteSpace(package.Process.ProcessId)
            ? meta.ProcessId
            : package.Process.ProcessId!.Trim();
        var version = string.IsNullOrWhiteSpace(package.Process.Version)
            ? meta.Version
            : package.Process.Version!.Trim();

        var entity = new ProcessFileEntity
        {
            ProcessId = processId,
            ProcessName = meta.ProcessName,
            ProcessCode = meta.ProcessCode,
            Version = version,
            Status = 1,
            XmlContent = xml
        };
        Wf.SaveProcessFile(entity);
        Wf.UpdateProcessUsingState(processId, version, 1);
    }

    public void EnsureSeed(ScenarioPackage package)
    {
        foreach (var (key, actor) in package.Seed.Actors)
        {
            Resource.UpsertActor(actor.UserId, actor.UserName ?? key);
        }
    }

    public void ExecuteStep(ScenarioStep step, StepOverrides? overrides, RunContext ctx)
    {
        var verb = (overrides?.Actor is null ? step.Verb : step.Verb).Trim();
        var actorKey = overrides?.Actor ?? step.Actor;
        var actor = ResolveActor(ctx, actorKey);

        var verbKey = verb.ToLowerInvariant();
        switch (verbKey)
        {
            case "start":
                ExecuteStart(step, actor, ctx);
                break;
            case "approve":
            case "run":
                ExecuteApprove(actor, ctx);
                break;
            default:
                throw new NotSupportedException($"Skeleton host does not support verb '{step.Verb}'. Add in a later slice.");
        }
    }

    public ScenarioSnapshot CreateSnapshot(RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
        {
            return new ScenarioSnapshot
            {
                ProcessInstanceId = null,
                ProcessStatus = null,
                OpenTasks = []
            };
        }

        var pi = Wf.GetProcessInstance(ctx.ProcessInstanceId!);
        var statusName = pi?.ProcessState is short code
            ? ((ProcessStateEnum)code).ToString()
            : null;
        var open = ListOpenTasks(ctx.ProcessInstanceId!);
        return new ScenarioSnapshot
        {
            ProcessInstanceId = ctx.ProcessInstanceId,
            ProcessStatus = statusName,
            ProcessStateCode = pi?.ProcessState,
            OpenTasks = open
        };
    }

    public void DeleteInstance(string processInstanceId, bool forced = true)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return;
        try
        {
            Client.ManagerFactory.ProcessInstances.Delete(processInstanceId.Trim(), forced);
        }
        catch (Exception ex) when (ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                                   || ex.Message.Contains("不存在", StringComparison.OrdinalIgnoreCase))
        {
            // 幂等：已不存在
        }
    }

    void ExecuteStart(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var processId = string.IsNullOrWhiteSpace(ctx.Package.Process.ProcessId)
            ? ReadProcessMeta(File.ReadAllText(ctx.Package.ResolvedProcessFile)).ProcessId
            : ctx.Package.Process.ProcessId!.Trim();
        var version = string.IsNullOrWhiteSpace(ctx.Package.Process.Version) ? "1" : ctx.Package.Process.Version!.Trim();
        ctx.ProcessId = processId;
        ctx.Version = version;

        // 第一岗办理人：args.assignee / toActor → seed.approver → 发起人本人
        var assignee = ResolveFirstHopAssignee(step, ctx, actor);
        var performers = ResolveFirstHopPerformers(
            processId, version, assignee.UserId, assignee.UserName ?? assignee.UserId);
        var bizPk = string.IsNullOrWhiteSpace(ctx.Package.Seed.BusinessKey)
            ? Guid.NewGuid().ToString("N")
            : ctx.Package.Seed.BusinessKey!;

        var builder = Client.CreateRunBuilder(actor.UserId, actor.UserName ?? actor.UserId)
            .UseProcess(processId, version)
            .UseBiz(bizPk, "scenario", bizName: "scenario");
        if (performers is not null)
            builder.NextStep(performers);

        var exec = builder.Start();
        EnsureSuccess(exec, "start");
        if (string.IsNullOrWhiteSpace(exec.ProcessInstanceIdStarted))
            throw new InvalidOperationException("Start succeeded but ProcessInstanceIdStarted is empty.");
        ctx.ProcessInstanceId = exec.ProcessInstanceIdStarted;
    }

    void ExecuteApprove(ScenarioActor actor, RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            throw new InvalidOperationException("approve requires processInstanceId from start.");

        var task = ListOpenTasks(ctx.ProcessInstanceId!)
            .FirstOrDefault(t => string.Equals(t.UserId, actor.UserId, StringComparison.OrdinalIgnoreCase))
            ?? ListOpenTasks(ctx.ProcessInstanceId!).FirstOrDefault()
            ?? throw new InvalidOperationException($"No open task for processInstanceId={ctx.ProcessInstanceId}");

        var view = Wf.GetTaskView(task.TaskId)
                   ?? throw new InvalidOperationException($"TaskView not found: {task.TaskId}");

        var command = new FlowCommandContext
        {
            UserId = actor.UserId,
            UserName = actor.UserName ?? actor.UserId,
            TaskId = view.TaskId,
            ProcessId = view.ProcessId,
            Version = string.IsNullOrWhiteSpace(view.Version) ? ctx.Version : view.Version,
            ProcessInstanceId = view.ProcessInstanceId,
            ActivityInstanceId = view.ActivityInstanceId,
            BizChannel = string.IsNullOrWhiteSpace(view.BizChannel) ? "scenario" : view.BizChannel,
            BizPK = string.IsNullOrWhiteSpace(view.BizPK) ? view.ProcessInstanceId : view.BizPK
        };
        command.NextActivityPerformers = ResolveNextPerformerPlaceholders(command);

        var exec = Client.CreateRunBuilder(command).Run();
        EnsureSuccess(exec, "approve");
    }

    IDictionary<string, PerformerList>? ResolveFirstHopPerformers(
        string processId, string version, string userId, string userName)
    {
        try
        {
            var tasks = Wf.GetTaskActivityList(processId, version);
            var first = tasks?.FirstOrDefault(a => !string.IsNullOrWhiteSpace(a?.ActivityId));
            if (first is null)
            {
                var act = Wf.GetFirstActivity(processId, version);
                if (act is null || string.IsNullOrWhiteSpace(act.ActivityId))
                    return null;
                first = act;
            }

            return new Dictionary<string, PerformerList>
            {
                [first.ActivityId!] = new PerformerList { new Performer(userId, userName) }
            };
        }
        catch
        {
            return null;
        }
    }

    IDictionary<string, PerformerList> ResolveNextPerformerPlaceholders(FlowCommandContext context)
    {
        var map = new Dictionary<string, PerformerList>(StringComparer.Ordinal);
        try
        {
            var next = Wf.GetNextActivityTree(context, context.Conditions);
            if (next is not null)
            {
                foreach (var node in next)
                {
                    if (string.IsNullOrWhiteSpace(node?.ActivityId))
                        continue;
                    map[node.ActivityId!] = new PerformerList();
                }
            }
        }
        catch
        {
            /* fall through */
        }

        if (map.Count == 0)
            map["EndEvent_1"] = new PerformerList();
        return map;
    }

    List<OpenTaskInfo> ListOpenTasks(string processInstanceId)
    {
        var result = new List<OpenTaskInfo>();
        var activities = Wf.GetActivityInstanceList(processInstanceId) ?? Array.Empty<ActivityInstanceEntity>();
        foreach (var ai in activities)
        {
            if (ai is null || string.IsNullOrWhiteSpace(ai.ActivityInstanceId))
                continue;
            if (ai.ActivityType != (short)ActivityTypeEnum.TaskNode
                && ai.ActivityType != (short)ActivityTypeEnum.MultiSignNode)
                continue;
            if (ai.ActivityState is not ((short)ActivityStateEnum.Ready or (short)ActivityStateEnum.Running))
                continue;

            var tasks = Client.ManagerFactory.Tasks.GetTaskListByActivity(processInstanceId, ai.ActivityInstanceId)
                        ?? [];
            foreach (var t in tasks)
            {
                if (t.TaskState is not ((short)TaskStateEnum.Waiting or (short)TaskStateEnum.Reading))
                    continue;
                result.Add(new OpenTaskInfo
                {
                    TaskId = t.TaskId,
                    UserId = t.SignId,
                    UserName = t.SignName,
                    ActivityId = ai.ActivityId,
                    TaskState = t.TaskState ?? 0
                });
            }
        }

        return result;
    }

    static ScenarioActor ResolveFirstHopAssignee(ScenarioStep step, RunContext ctx, ScenarioActor starter)
    {
        var key = TryGetArg(step, "assignee")
                  ?? TryGetArg(step, "toActor");
        if (!string.IsNullOrWhiteSpace(key))
            return ResolveActor(ctx, key);
        if (ctx.ActorMap.TryGetValue("approver", out var approver))
            return approver;
        return starter;
    }

    static ScenarioActor ResolveActor(RunContext ctx, string? actorKey)
    {
        if (string.IsNullOrWhiteSpace(actorKey))
            throw new InvalidOperationException("step.actor required");
        if (!ctx.ActorMap.TryGetValue(actorKey, out var actor))
            throw new InvalidOperationException($"Unknown actor '{actorKey}'");
        return actor;
    }

    static void EnsureSuccess(WfExecutedResult exec, string verb)
    {
        if (exec.Status == WfExecutedStatus.Success)
            return;
        throw new InvalidOperationException(
            $"{verb} failed: status={exec.Status} reason={exec.ReasonCode} message={exec.Message} exceptionType={exec.ExceptionType}");
    }

    static string? TryGetArg(ScenarioStep step, string name)
    {
        if (step.Args is null || !step.Args.TryGetValue(name, out var el))
            return null;
        return el.ValueKind == System.Text.Json.JsonValueKind.String ? el.GetString() : el.ToString();
    }

    static (string ProcessId, string ProcessName, string ProcessCode, string Version) ReadProcessMeta(string xml)
    {
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        var nsmgr = new XmlNamespaceManager(doc.NameTable);
        nsmgr.AddNamespace("bpmn", "http://www.omg.org/spec/BPMN/20100524/MODEL");
        nsmgr.AddNamespace("sf", "http://www.sailflow.com/schema/sf");

        var process = doc.SelectSingleNode("//bpmn:process", nsmgr) as XmlElement
                      ?? throw new InvalidOperationException("bpmn:process not found in definition");
        var bpmnId = process.GetAttribute("id");
        var name = process.GetAttribute("name");
        if (string.IsNullOrWhiteSpace(name))
            name = bpmnId;
        var code = process.GetAttribute("code", "http://www.sailflow.com/schema/sf");
        if (string.IsNullOrWhiteSpace(code))
            code = bpmnId;
        var version = process.GetAttribute("version", "http://www.sailflow.com/schema/sf");
        if (string.IsNullOrWhiteSpace(version))
            version = "1";

        // 逻辑 ProcessId：优先从 bpmn id 中嵌的 Guid；否则稳定派生（场景 JSON 的 process.processId 可覆盖）
        var processId = DeriveProcessId(bpmnId);
        return (processId, name, code, version);
    }

    static string DeriveProcessId(string bpmnProcessId)
    {
        const string prefix = "Process_";
        if (bpmnProcessId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            var hex = bpmnProcessId[prefix.Length..];
            if (hex.Length == 32 && Guid.TryParseExact(hex, "N", out var g))
                return g.ToString();
        }

        if (Guid.TryParse(bpmnProcessId, out var direct))
            return direct.ToString();

        var bytes = System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(bpmnProcessId));
        return new Guid(bytes).ToString();
    }
}
