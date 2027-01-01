using System.Xml;
using Microsoft.Extensions.Configuration;
using mooSQL.config;
using mooSQL.data;
using sailflow.assignee;
using sailflow.assignee.Hosting;
using sailflow.biz.Hosting;
using sailflow.biz.query;
using sailflow.data;
using sailflow.factory;
using sailflow.hooks;
using sailflow.hosting;
using sailflow.hub.Form;
using sailflow.hub.Hosting;
using sailflow.nextStep;
using sailflow.result;
using sailflow.scenario.core.Abstractions;
using sailflow.scenario.core.Model;
using sailflow.scenario.core.Pipeline;
using sailflow.service;
using sailflow.signal;
using sailflow.utils;
using Action = System.Action;
using TriggerTypeEnum = sailflow.xml.TriggerTypeEnum;

namespace sailflow.scenario.engine;

/// <summary>引擎套件 Host：按 SQLite 路径进程级复用 SailClient（套件可各用一库）。</summary>
public partial class EngineScenarioHost : IScenarioHost
{
    static readonly object Gate = new();
    static readonly Dictionary<string, SharedEnv> Envs = new(StringComparer.OrdinalIgnoreCase);

    sealed class SharedEnv
    {
        public required SailClient Client { get; init; }
        public required ScenarioResourceService Resource { get; init; }
        public required ScenarioLogCapture Log { get; init; }
    }

    SharedEnv? _env;

    /// <summary>在首次建 Client 时追加服务（如 bizhooks 探针）。须在该库路径首次 EnsureEnvironment 前设置。</summary>
    public Action<ISailCollection>? ConfigureServicesExtra { get; set; }

    /// <summary>每个场景 Run 开始时回调（清空账本等）。</summary>
    public Action? OnScenarioBegin { get; set; }

    /// <summary>EnsureProcess 之后回调（如按 options 打开 Notifier 抑制）。</summary>
    public Action<ScenarioPackage>? OnPackageReady { get; set; }

    /// <summary>Build 前追加 Host 特性（超时打戳、自动过 Hook 等）。须在该库路径首次 EnsureEnvironment 前设置。</summary>
    public Action<SailClientBuilder>? ConfigureBuilderExtra { get; set; }

    /// <summary>Client Build 完成后回调（挂办理人 Filter、建宿主表）。</summary>
    public Action<SailClient>? OnClientReady { get; set; }

    protected SailClient Client => _env?.Client
        ?? throw new InvalidOperationException("Call EnsureEnvironment first.");

    ScenarioResourceService Resource => _env?.Resource
        ?? throw new InvalidOperationException("Call EnsureEnvironment first.");

    ScenarioLogCapture Log => _env?.Log
        ?? throw new InvalidOperationException("Call EnsureEnvironment first.");

    protected IWorkflowService Wf => new WorkflowService(Client);

    WorkflowQueryService Queries => new(Client);

    public void EnsureEnvironment(string dbPath)
    {
        var full = Path.GetFullPath(dbPath);
        lock (Gate)
        {
            if (Envs.TryGetValue(full, out var existing))
            {
                _env = existing;
                existing.Log.Clear();
                DrainHookOutbox();
                OnScenarioBegin?.Invoke();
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
            var log = new ScenarioLogCapture();
            var extra = ConfigureServicesExtra;

            var builder = SailConfigBizExtensions.CreateBuilder(configuration)
                .UseDatabase(db)
                .UseBizJson()
                .UseBizAssignees()
                .UseMessageQueue(new ScenarioRecordingMessageQueue(log))
                .useLogger(log)
                .ConfigureServices(s =>
                {
                    s.UseForm();
                    s.UseResource(resource);
                    s.UseScenarioDebugCapture(log);
                    s.AddFeature(new SailFeatureDescriptor
                    {
                        Name = "Scenario.Schema",
                        Phase = SailFeaturePhase.PostBuild,
                        Order = 900,
                        DependsOn = new[] { SailFeatureNames.Database },
                        PostBuild = (c, _) =>
                        {
                            ScenarioSchema.EnsureCoreTables(c);
                            // S13：仅 S13_PREPARE 缺 days 时注入 1（SetIfAbsent，不覆盖 step 条件袋）
                            // S120：S120_FILTER 把 UserTask_Ceo 标 Disabled
                            c.UseNextStepRoute(r =>
                            {
                                r.IfCondition(
                                    ctx =>
                                    {
                                        if (ctx?.Conditions == null) return;
                                        if (!ctx.Conditions.ContainsKey("days"))
                                            ctx.Conditions["days"] = "1";
                                    },
                                    o => o.ProcessCodes = new[] { "S13_PREPARE" });
                                r.AddFilter(
                                    new ScenarioHideCeoFilter(),
                                    o => o.ProcessCodes = new[] { "S120_FILTER" });
                            });
                            c.useAssigneeBusinessCallback("ScenarioDuty", ctx =>
                            {
                                var list = new PerformerList();
                                var raw = ctx.Context?.Conditions != null
                                          && ctx.Context.Conditions.TryGetValue("dutyUser", out var duty)
                                    ? duty
                                    : null;
                                if (!string.IsNullOrWhiteSpace(raw))
                                {
                                    foreach (var id in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                                        list.Add(new Performer(id, id) { SignKind = (int)SignKindEnum.User });
                                }
                                return list;
                            });
                            c.useAssigneeFilter(new ScenarioDropUserFilter());
                        }
                    });
                    extra?.Invoke(s);
                });
            ConfigureBuilderExtra?.Invoke(builder);
            var client = builder.Build();
            OnClientReady?.Invoke(client);

            var env = new SharedEnv { Client = client, Resource = resource, Log = log };
            Envs[full] = env;
            _env = env;
            log.Clear();
            DrainHookOutbox();
            OnScenarioBegin?.Invoke();
        }
    }

    public void EnsureProcess(ScenarioPackage package)
    {
        var companions = DeployCompanions(package);
        var xml = File.ReadAllText(package.ResolvedProcessFile);
        if (companions.Count > 0)
            xml = BindReferencedSubProcessDefIds(xml, companions);

        var meta = ReadProcessMeta(xml);
        var processId = string.IsNullOrWhiteSpace(package.Process.ProcessId)
            ? meta.ProcessId
            : package.Process.ProcessId!.Trim();
        var version = string.IsNullOrWhiteSpace(package.Process.Version)
            ? meta.Version
            : package.Process.Version!.Trim();

        SaveAndEnableProcess(processId, meta.ProcessName, meta.ProcessCode, version, xml);
        OnPackageReady?.Invoke(package);
    }

    List<DeployedCompanion> DeployCompanions(ScenarioPackage package)
    {
        var deployed = new List<DeployedCompanion>();
        if (package.Companions is null || package.Companions.Count == 0)
            return deployed;

        for (var i = 0; i < package.Companions.Count; i++)
        {
            var spec = package.Companions[i];
            var file = i < package.ResolvedCompanionFiles.Count
                ? package.ResolvedCompanionFiles[i]
                : throw new InvalidOperationException($"companion[{i}] file not resolved");
            var xml = File.ReadAllText(file);
            var meta = ReadProcessMeta(xml);
            var processId = string.IsNullOrWhiteSpace(spec.ProcessId)
                ? meta.ProcessId
                : spec.ProcessId!.Trim();
            var version = string.IsNullOrWhiteSpace(spec.Version)
                ? meta.Version
                : spec.Version!.Trim();
            SaveAndEnableProcess(processId, meta.ProcessName, meta.ProcessCode, version, xml);
            var saved = Client.ManagerFactory.Processes.GetByVersion(processId, version)
                ?? throw new InvalidOperationException($"companion process not found after save: {processId}/{version}");
            deployed.Add(new DeployedCompanion(processId, meta.BpmnProcessId, saved.ProcessDefId ?? ""));
        }

        return deployed;
    }

    void SaveAndEnableProcess(string processId, string processName, string processCode, string version, string xml)
    {
        var entity = new ProcessFileEntity
        {
            ProcessId = processId,
            ProcessName = processName,
            ProcessCode = processCode,
            Version = version,
            Status = 1,
            XmlContent = xml
        };
        Wf.SaveProcessFile(entity);
        Wf.UpdateProcessUsingState(processId, version, 1);
        // 消息/定时启动依赖 p_start_type + p_start_expression；Save 本身不回写
        Client.ManagerFactory.Processes.SetProcessTimerType(processId, version);
    }

    static string BindReferencedSubProcessDefIds(string parentXml, IReadOnlyList<DeployedCompanion> companions)
    {
        var doc = new XmlDocument();
        doc.LoadXml(parentXml);
        var nsmgr = new XmlNamespaceManager(doc.NameTable);
        nsmgr.AddNamespace("bpmn", "http://www.omg.org/spec/BPMN/20100524/MODEL");
        nsmgr.AddNamespace("sf", "http://www.sailflow.com/schema/sf");
        var nodes = doc.SelectNodes("//sf:subInfo", nsmgr);
        if (nodes == null || nodes.Count == 0)
            return parentXml;

        var changed = false;
        foreach (XmlElement info in nodes)
        {
            var subProcessId = info.GetAttribute("subProcessId");
            if (string.IsNullOrWhiteSpace(subProcessId))
                continue;
            var match = companions.FirstOrDefault(c =>
                string.Equals(c.ProcessId, subProcessId, StringComparison.OrdinalIgnoreCase)
                || string.Equals(c.BpmnProcessId, subProcessId, StringComparison.OrdinalIgnoreCase));
            if (match is null || string.IsNullOrWhiteSpace(match.ProcessDefId))
                continue;
            info.SetAttribute("subId", match.ProcessDefId);
            info.SetAttribute("subProcessId", match.ProcessId);
            changed = true;
        }

        return changed ? doc.OuterXml : parentXml;
    }

    sealed record DeployedCompanion(string ProcessId, string BpmnProcessId, string ProcessDefId);

    public void EnsureSeed(ScenarioPackage package)
    {
        foreach (var (key, actor) in package.Seed.Actors)
        {
            Resource.UpsertActor(actor.UserId, actor.UserName ?? key);
        }
    }

    public virtual void ExecuteStep(ScenarioStep step, StepOverrides? overrides, RunContext ctx)
    {
        var verb = step.Verb.Trim();
        var actorKey = overrides?.Actor ?? step.Actor;
        var actor = ResolveActor(ctx, actorKey);
        var line = $"step:{verb} actor={actor.UserId}";
        Log.AddTrace($"步骤 · {verb}", $"actor={actor.UserId}", actor.UserName ?? actor.UserId);
        ctx.LogLines.Add(line);

        switch (verb.ToLowerInvariant())
        {
            case "start":
                ExecuteStart(step, actor, ctx);
                break;
            case "startbymessage":
                ExecuteStartByMessage(step, actor, ctx);
                break;
            case "startbytimer":
                ExecuteStartByTimer(step, actor, ctx);
                break;
            case "savevariable":
                ExecuteSaveVariable(step, actor, ctx);
                break;
            case "approve":
            case "run":
                ExecuteApprove(step, actor, ctx);
                break;
            case "reject":
                ExecuteReject(step, actor, ctx);
                break;
            case "sendback":
                ExecuteSendBack(step, actor, ctx);
                break;
            case "resend":
                ExecuteResend(step, actor, ctx);
                break;
            case "signforward":
                ExecuteSignForward(step, actor, ctx);
                break;
            case "transfer":
                ExecuteAssigneeTargets(step, actor, ctx, b => b.Transfer(), "transfer");
                break;
            case "consult":
                ExecuteAssigneeTargets(step, actor, ctx, b => b.Consult(), "consult");
                break;
            case "acknowledge":
                ExecuteTaskVerb(step, actor, ctx, b => b.Acknowledge(), "acknowledge");
                break;
            case "recallconsult":
                ExecuteTaskVerb(step, actor, ctx, b => b.RecallConsult(), "recallConsult");
                break;
            case "changeassignee":
                ExecuteAssigneeTargets(step, actor, ctx, b => b.ChangeAssignee(), "changeAssignee",
                    adminOps: true, allowPickAnyOpenTask: true);
                break;
            case "removeassignee":
                ExecuteAssigneeTargets(step, actor, ctx, b => b.RemoveAssignee(), "removeAssignee");
                break;
            case "takeon":
            case "claim":
                ExecuteTaskVerb(step, actor, ctx, b => b.TakeOn(), "takeOn");
                break;
            case "delegate":
                ExecuteAssigneeTargets(step, actor, ctx, b => b.Delegate(), "delegate");
                break;
            case "addassignee":
                ExecuteAssigneeTargets(step, actor, ctx, b => b.AddAssignee(), "addAssignee");
                break;
            case "addassist":
                ExecuteAssigneeTargets(step, actor, ctx, b => b.AddAssist(), "addAssist");
                break;
            case "addinform":
                ExecuteAssigneeTargets(step, actor, ctx, b => b.AddInform(), "addInform");
                break;
            case "urge":
                ExecuteTaskVerb(step, actor, ctx, b => b.Urge(), "urge", allowPickAnyOpenTask: true);
                break;
            case "copyto":
                ExecuteCopyto(step, actor, ctx);
                break;
            case "suspend":
                ExecuteTaskVerb(step, actor, ctx, b => b.Suspend(), "suspend");
                break;
            case "resume":
                ExecuteInstanceVerb(step, actor, ctx, b => b.Resume(), "resume");
                break;
            case "cancel":
                ExecuteInstanceVerb(step, actor, ctx, b => b.Cancel(), "cancel");
                break;
            case "withdraw":
                ExecuteWithdraw(step, actor, ctx);
                break;
            case "jump":
                ExecuteJump(step, actor, ctx);
                break;
            case "close":
                ExecuteClose(step, actor, ctx);
                break;
            case "discard":
                ExecuteInstanceVerb(step, actor, ctx, b => b.Discard(), "discard");
                break;
            case "terminate":
                ExecuteInstanceVerb(step, actor, ctx, b => b.Terminate(), "terminate");
                break;
            case "revise":
                ExecuteRevise(step, actor, ctx);
                break;
            case "reverse":
                ExecuteReverse(step, actor, ctx);
                break;
            case "runauto":
                ExecuteRunAuto(step, actor, ctx);
                break;
            case "consumemessage":
                ExecuteConsumeMessage(step, actor, ctx);
                break;
            case "consumesignal":
                ExecuteConsumeSignal(step, actor, ctx);
                break;
            case "queryready":
            case "querycompleted":
            case "querytaskview":
            case "querynextstep":
            case "querypreviousstep":
                ExecuteQuery(step, actor, ctx);
                break;
            default:
                throw new NotSupportedException($"Host does not support verb '{step.Verb}' yet.");
        }
    }

    public ScenarioSnapshot CreateSnapshot(RunContext ctx)
    {
        var actorIds = ctx.ActorMap.ToDictionary(
            kv => kv.Key,
            kv => kv.Value.UserId,
            StringComparer.OrdinalIgnoreCase);
        var seedActors = ctx.ActorMap.Select(kv => new sailflow.scenario.core.Reporting.SceneField
        {
            Key = kv.Key,
            Value = $"{kv.Value.UserName ?? kv.Value.UserId} ({kv.Value.UserId})"
        }).ToList();

        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
        {
            var emptyLogs = MergeLogs(ctx);
            return new ScenarioSnapshot
            {
                ProcessInstanceId = null,
                ProcessStatus = null,
                EndedDateTime = null,
                OpenTasks = [],
                LeftSeats = [],
                TrackVerbs = [],
                CommandTrackVerbs = [],
                InvalidForwardFrom = [],
                InvalidRunFrom = [],
                LogLines = emptyLogs,
                Traces = Log.SnapshotTraces(),
                Scene = new sailflow.scenario.core.Reporting.SceneView
                {
                    Summary = "尚无流程实例",
                    SeedActors = seedActors,
                    ProcessFields =
                    [
                        new() { Key = "流程实例", Value = "—" },
                        new() { Key = "业务主键", Value = ctx.BizPK ?? "—" },
                        new() { Key = "流程定义", Value = $"{ctx.ProcessId ?? ctx.Package.Process.ProcessId ?? "—"} / {ctx.Version}" },
                        new() { Key = "场景", Value = $"{ctx.Package.Suite}/{ctx.Package.Id}" }
                    ]
                },
                StepOutcomes = ctx.StepOutcomes.ToList(),
                ActorUserIds = actorIds,
                Queries = CopyQueries(ctx)
            };
        }

        DrainHookOutbox();
        var logs = MergeLogs(ctx);
        var pi = Wf.GetProcessInstance(ctx.ProcessInstanceId!);
        var statusName = pi?.ProcessState is short code
            ? ((ProcessStateEnum)code).ToString()
            : null;
        var open = ListOpenTasks(ctx.ProcessInstanceId!, ctx.BizPK)
            .Where(t => t.ActivityType is not (
                (short)ActivityTypeEnum.SubProcessNode
                or (short)ActivityTypeEnum.GatewayNode
                or (short)ActivityTypeEnum.StartNode
                or (short)ActivityTypeEnum.EndNode))
            .ToList();
        if (ctx.Package.Tags.Contains("fission-audit"))
            logs = logs.Concat(FissionAuditSnapshot(ctx.ProcessInstanceId!, pi?.ProcessId)).ToList();
        if (ctx.Package.Tags.Contains("manager-lifecycle"))
        {
            // MergeLogs 会去重，重复触发必须从原始记录计数。
            var captured = Log.Snapshot();
            var events = new[] { "OnProcessCanceled", "OnProcessDiscarded", "OnProcessTerminated" };
            var counts = events.Select(name =>
            {
                var key = $"lifecycle:{name}:{ctx.ProcessInstanceId}";
                return $"manager:{name}={captured.Count(line => string.Equals(line, key, StringComparison.OrdinalIgnoreCase))}";
            });
            logs = logs.Concat(counts).ToList();
        }
        var scene = BuildSceneView(ctx, pi, statusName, open, seedActors);
        return new ScenarioSnapshot
        {
            ProcessInstanceId = ctx.ProcessInstanceId,
            ProcessStatus = statusName,
            ProcessStateCode = pi?.ProcessState,
            EndedDateTime = pi?.EndedDateTime,
            OpenTasks = open,
            LeftSeats = ListLeftSeats(ctx.ProcessInstanceId!, ctx.BizPK),
            TrackVerbs = ListTrackVerbs(ctx),
            CommandTrackVerbs = ListCommandTrackVerbs(ctx),
            InvalidForwardFrom = ListInvalidForwardFrom(ctx),
            InvalidRunFrom = ListInvalidRunFrom(ctx),
            LogLines = logs,
            Traces = Log.SnapshotTraces(),
            Scene = scene,
            StepOutcomes = ctx.StepOutcomes.ToList(),
            ActorUserIds = actorIds,
            Queries = CopyQueries(ctx)
        };
    }

    static IReadOnlyDictionary<string, QueryCapture> CopyQueries(RunContext ctx)
        => new Dictionary<string, QueryCapture>(ctx.Queries, StringComparer.OrdinalIgnoreCase);

    sailflow.scenario.core.Reporting.SceneView BuildSceneView(
        RunContext ctx,
        ProcessInstanceEntity? pi,
        string? statusName,
        IReadOnlyList<OpenTaskInfo> openTasks,
        List<sailflow.scenario.core.Reporting.SceneField> seedActors)
    {
        var piId = ctx.ProcessInstanceId!;
        var fields = new List<sailflow.scenario.core.Reporting.SceneField>();
        void F(string k, string? v) => fields.Add(new() { Key = k, Value = string.IsNullOrWhiteSpace(v) ? "—" : v! });

        F("流程实例", piId);
        F("状态", statusName ?? (pi?.ProcessState?.ToString()));
        F("流程定义", pi is null ? $"{ctx.ProcessId}/{ctx.Version}" : $"{pi.ProcessId} / {pi.Version}");
        F("流程名", pi?.ProcessName);
        F("标题", pi?.Title);
        F("业务主键", pi?.BizPK ?? ctx.BizPK);
        F("业务通道", pi?.BizChannel);
        F("业务类型", pi?.BizType);
        F("发起人", pi is null ? null : $"{pi.CreatedUserName} ({pi.CreatedUserId})");
        F("创建时间", pi?.CreatedDateTime?.ToString("yyyy-MM-dd HH:mm:ss"));
        F("更新时间", pi?.UpdatedDateTime?.ToString("yyyy-MM-dd HH:mm:ss"));
        F("办结时间", pi?.EndedDateTime?.ToString("yyyy-MM-dd HH:mm:ss"));
        F("子流程", pi?.SubProcessType is short spt ? ((SubProcessTypeEnum)spt).ToString() : null);

        var openCards = openTasks.Select(t => ComposeCard(
            title: t.ActivityId ?? "打开待办",
            badge: TaskStateName(t.TaskState),
            subtitle: $"办理 {t.UserName ?? "—"}（{t.UserId ?? "—"}）",
            meta: $"任务 {FullId(t.TaskId)}",
            detail: $"活动类型 {ActivityTypeName(t.ActivityType)}",
            chips: [TaskStateName(t.TaskState), ActivityTypeName(t.ActivityType)],
            fields:
            [
                ("任务Id", t.TaskId),
                ("活动Id", t.ActivityId),
                ("办理人", t.UserName),
                ("办理人Id", t.UserId),
                ("任务状态", TaskStateName(t.TaskState)),
                ("活动类型", ActivityTypeName(t.ActivityType))
            ]
        )).ToList();

        var activities = new List<sailflow.scenario.core.Reporting.SceneCard>();
        var tasks = new List<sailflow.scenario.core.Reporting.SceneCard>();
        foreach (var relatedPi in ResolveRelatedProcessInstanceIds(piId, ctx.BizPK ?? pi?.BizPK))
        {
            var ais = Wf.GetActivityInstanceList(relatedPi) ?? Array.Empty<ActivityInstanceEntity>();
            foreach (var ai in ais.Where(a => a is not null).OrderBy(a => a.CreatedDateTime))
            {
                var who = string.IsNullOrWhiteSpace(ai.SignNames) ? "—" : ai.SignNames;
                var group = string.IsNullOrWhiteSpace(ai.GroupId)
                    ? null
                    : $"组 {ai.GroupName ?? ai.GroupId}" + (string.IsNullOrWhiteSpace(ai.GroupRole) ? "" : $"/{ai.GroupRole}");
                var unit = string.IsNullOrWhiteSpace(ai.UnitName) ? null : $"单位 {ai.UnitName}";
                activities.Add(ComposeCard(
                    title: ai.ActivityName ?? ai.ActivityCode ?? ai.ActivityId ?? "活动",
                    badge: ActivityStateName(ai.ActivityState),
                    subtitle: $"{ActivityTypeName(ai.ActivityType)} · 办理人 {who}",
                    meta: $"实例 {FullId(ai.ActivityInstanceId)} · 节点 {ai.ActivityId ?? "—"}" +
                          (relatedPi == piId ? "" : $" · 子流程 {FullId(relatedPi)}"),
                    detail: JoinParts(
                        group,
                        unit,
                        ai.Weight is null ? null : $"票权 {ai.Weight}",
                        ai.CreatedDateTime is null ? null : ai.CreatedDateTime.Value.ToString("MM-dd HH:mm:ss")),
                    chips: ChipList(
                        ActivityStateName(ai.ActivityState),
                        ActivityTypeName(ai.ActivityType),
                        ai.WorkItemType is null ? null : $"WorkItem={ai.WorkItemType}",
                        ai.GateWayTypeId is null ? null : $"GW={ai.GateWayTypeId}",
                        string.IsNullOrWhiteSpace(ai.ActivityCode) ? null : ai.ActivityCode),
                    fields:
                    [
                        ("活动实例Id", ai.ActivityInstanceId),
                        ("流程实例Id", relatedPi),
                        ("活动Id", ai.ActivityId),
                        ("活动编码", ai.ActivityCode),
                        ("活动名称", ai.ActivityName),
                        ("类型", ActivityTypeName(ai.ActivityType)),
                        ("状态", ActivityStateName(ai.ActivityState)),
                        ("工作项", ai.WorkItemType?.ToString()),
                        ("办理人汇总", ai.SignNames),
                        ("办理人Ids", ai.SignIds),
                        ("组别Id", ai.GroupId),
                        ("组别名", ai.GroupName),
                        ("组角色", ai.GroupRole),
                        ("单位Id", ai.UnitId),
                        ("单位名", ai.UnitName),
                        ("票权", ai.Weight?.ToString()),
                        ("代理SignId", ai.ProxySignId),
                        ("网关类型", ai.GateWayTypeId?.ToString()),
                        ("BizPK", ai.BizPK),
                        ("创建时间", ai.CreatedDateTime?.ToString("yyyy-MM-dd HH:mm:ss"))
                    ]
                ));

                var tkList = Client.ManagerFactory.Tasks.GetTaskListByActivity(relatedPi, ai.ActivityInstanceId) ?? [];
                foreach (var t in tkList.OrderBy(x => x.CreatedDateTime))
                {
                    tasks.Add(ComposeCard(
                        title: t.ActivityName ?? t.ActivityId ?? "任务",
                        badge: TaskStateName(t.TaskState),
                        subtitle: $"{t.SignName ?? "—"}（{t.SignId ?? "—"}）" +
                                  (t.AssigneeRole is null ? "" : $" · 角色 {t.AssigneeRole}"),
                        meta: $"任务 {FullId(t.TaskId)} · 活动实例 {FullId(t.ActivityInstanceId)}",
                        detail: JoinParts(
                            string.IsNullOrWhiteSpace(t.EndType) ? null : $"结束 {t.EndType} {t.EndText}".Trim(),
                            string.IsNullOrWhiteSpace(t.EntrustedTaskId) ? null : $"委托自 {FullId(t.EntrustedTaskId)}",
                            string.IsNullOrWhiteSpace(t.ConsultSrcTaskId) ? null : $"沟通源 {FullId(t.ConsultSrcTaskId)}",
                            t.Weight is null ? null : $"票权 {t.Weight}",
                            t.Hurry is null or 0 ? null : $"缓急 {t.Hurry}",
                            t.CreatedDateTime is null ? null : t.CreatedDateTime.Value.ToString("MM-dd HH:mm:ss")),
                        chips: ChipList(
                            TaskStateName(t.TaskState),
                            t.TaskType is null ? null : $"Type={t.TaskType}",
                            t.SignKind is null ? null : $"Kind={t.SignKind}",
                            t.Idx is null or 0 ? null : $"#{t.Idx}"),
                        fields:
                        [
                            ("任务Id", t.TaskId),
                            ("活动实例Id", t.ActivityInstanceId),
                            ("流程实例Id", t.ProcessInstanceId ?? relatedPi),
                            ("活动Id", t.ActivityId),
                            ("活动名称", t.ActivityName),
                            ("状态", TaskStateName(t.TaskState)),
                            ("任务类型", t.TaskType?.ToString()),
                            ("办理人", t.SignName),
                            ("办理人Id", t.SignId),
                            ("SignKind", t.SignKind?.ToString()),
                            ("办理角色", t.AssigneeRole?.ToString()),
                            ("序号Idx", t.Idx?.ToString()),
                            ("缓急", t.Hurry?.ToString()),
                            ("票权", t.Weight?.ToString()),
                            ("结束类型", t.EndType),
                            ("结束说明", t.EndText),
                            ("委托自", t.EntrustedTaskId),
                            ("代理SignId", t.ProxySignId),
                            ("沟通源任务", t.ConsultSrcTaskId),
                            ("BizPK", t.BizPK),
                            ("创建时间", t.CreatedDateTime?.ToString("yyyy-MM-dd HH:mm:ss"))
                        ]
                    ));
                }
            }
        }

        var tracks = new List<sailflow.scenario.core.Reporting.SceneCard>();
        if (!string.IsNullOrWhiteSpace(ctx.ProcessId) || !string.IsNullOrWhiteSpace(pi?.ProcessId))
        {
            var processId = ctx.ProcessId ?? pi!.ProcessId;
            var bizPk = ctx.BizPK ?? pi?.BizPK;
            if (!string.IsNullOrWhiteSpace(bizPk))
            {
                try
                {
                    var list = Client.ManagerFactory.Transitions
                        .GetTransitionInstanceListByProcessInstance(bizPk!, processId!, piId)
                        ?.OrderBy(t => t.CreatedDateTime)
                        .ThenBy(t => t.TrackId)
                        .ToList()
                        ?? [];
                    foreach (var t in list)
                    {
                        var verb = t.TransitionType is byte tt
                            ? ((TransitionTypeEnum)tt).ToString()
                            : (t.VerbId ?? "—");
                        var from = t.FromActName ?? t.FromActId ?? "—";
                        var to = t.ToActName ?? t.ToActId ?? "—";
                        tracks.Add(ComposeCard(
                            title: string.IsNullOrWhiteSpace(t.VerbId) ? verb : $"{verb} · {t.VerbId}",
                            badge: t.FlyingType is null or 0 ? "流转" : $"飞 {t.FlyingType}",
                            subtitle: $"{from}  →  {to}",
                            meta: $"轨迹 {FullId(t.TrackId)}" +
                                  (string.IsNullOrWhiteSpace(t.TaskId) ? "" : $" · 任务 {FullId(t.TaskId)}"),
                            detail: JoinParts(
                                $"{t.CreatedUserName ?? "—"}（{t.CreatedUserId ?? "—"}）",
                                string.IsNullOrWhiteSpace(t.UnitName) ? null : t.UnitName,
                                string.IsNullOrWhiteSpace(t.Msg) ? null : $"意见 {t.Msg}",
                                string.IsNullOrWhiteSpace(t.Attitude) ? null : $"态度 {t.Attitude}",
                                t.CreatedDateTime is null ? null : t.CreatedDateTime.Value.ToString("MM-dd HH:mm:ss")),
                            chips: ChipList(
                                verb,
                                t.VerbId,
                                string.IsNullOrWhiteSpace(t.TrackKind) ? null : t.TrackKind,
                                string.IsNullOrWhiteSpace(t.Source) ? null : t.Source,
                                t.ConditionParsedResult is null ? null : $"Cond={t.ConditionParsedResult}"),
                            fields:
                            [
                                ("轨迹Id", t.TrackId),
                                ("动词", t.VerbId),
                                ("转移类型", verb),
                                ("飞行类型", t.FlyingType?.ToString()),
                                ("来源活动", t.FromActName),
                                ("来源活动Id", t.FromActId),
                                ("来源活动实例", t.FromActInstanceId),
                                ("去向活动", t.ToActName),
                                ("去向活动Id", t.ToActId),
                                ("去向活动实例", t.ToActInstanceId),
                                ("办理人", t.CreatedUserName),
                                ("办理人Id", t.CreatedUserId),
                                ("单位Id", t.UnitId),
                                ("单位名", t.UnitName),
                                ("意见", t.Msg),
                                ("态度", t.Attitude),
                                ("来源", t.Source),
                                ("痕迹种类", t.TrackKind),
                                ("分组Key", t.GroupKey),
                                ("分组标题", t.GroupTitleSnapshot),
                                ("关联任务", t.TaskId),
                                ("条件结果", t.ConditionParsedResult?.ToString()),
                                ("作废", t.RecordStatusInvalid?.ToString()),
                                ("创建时间", t.CreatedDateTime?.ToString("yyyy-MM-dd HH:mm:ss"))
                            ]
                        ));
                    }
                }
                catch { /* ignore */ }
            }
        }

        return new sailflow.scenario.core.Reporting.SceneView
        {
            ProcessInstanceId = piId,
            ProcessStatus = statusName,
            BizPK = pi?.BizPK ?? ctx.BizPK,
            Summary =
                $"状态 {statusName ?? "—"} · 打开待办 {openCards.Count} · 活动 {activities.Count} · 任务 {tasks.Count} · 轨迹 {tracks.Count}",
            ProcessFields = fields,
            OpenTasks = openCards,
            Tasks = tasks,
            Activities = activities,
            Tracks = tracks,
            SeedActors = seedActors
        };
    }

    static sailflow.scenario.core.Reporting.SceneCard ComposeCard(
        string title,
        string badge,
        string subtitle,
        string meta,
        string detail,
        IEnumerable<string?> chips,
        params (string Key, string? Value)[] fields)
        => new()
        {
            Title = title,
            Badge = badge,
            Subtitle = subtitle,
            Meta = meta,
            Detail = detail,
            Chips = chips.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c!.Trim()).Distinct().ToList(),
            Fields = fields.Select(f => new sailflow.scenario.core.Reporting.SceneField
            {
                Key = f.Key,
                Value = string.IsNullOrWhiteSpace(f.Value) ? "—" : f.Value!
            }).ToList()
        };

    static string FullId(string? id) => string.IsNullOrWhiteSpace(id) ? "—" : id.Trim();

    static string JoinParts(params string?[] parts) =>
        string.Join(" · ", parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()));

    static IEnumerable<string?> ChipList(params string?[] chips) => chips;

    static string TaskStateName(short? state) =>
        state is null ? "—" : ((TaskStateEnum)state.Value).ToString();

    static string ActivityStateName(short? state) =>
        state is null ? "—" : ((ActivityStateEnum)state.Value).ToString();

    static string ActivityTypeName(short? type) =>
        type is null ? "—" : ((ActivityTypeEnum)type.Value).ToString();

    IReadOnlyList<string> MergeLogs(RunContext ctx)
    {
        var fromCapture = Log.Snapshot();
        if (fromCapture.Count == 0)
            return ctx.LogLines.ToList();
        if (ctx.LogLines.Count == 0)
            return fromCapture;
        return fromCapture.Concat(ctx.LogLines).Distinct(StringComparer.Ordinal).ToList();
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

        // 第一岗办理人：args.toActors / assignees / assignee / toActor → seed.approver → 发起人本人
        var assignees = ResolveFirstHopAssignees(step, ctx, actor);
        var performers = ResolveFirstHopPerformers(processId, version, assignees)
            ?? throw new InvalidOperationException(
                "start requires NextActivityPerformers but first-hop activity could not be resolved.");
        // 每次运转唯一 BizPK，避免 keep 残留实例触发 Started_IsRunningAlready
        var bizPk = string.IsNullOrWhiteSpace(ctx.Package.Seed.BusinessKey)
            ? Guid.NewGuid().ToString("N")
            : ctx.Package.Seed.BusinessKey!.Trim() + "-" + Guid.NewGuid().ToString("N")[..8];

        var builder = Client.CreateRunBuilder(actor.UserId, actor.UserName ?? actor.UserId)
            .UseProcess(processId, version)
            .UseBiz(bizPk, ResolveSeedBizChannel(ctx), bizName: "scenario")
            .NextStep(performers);
        ApplyConditions(builder, step, ctx);
        if (IsTruthyArg(step, "fissionHotShard"))
        {
            Client.useDataLifecycle(o => o.HotShardProcessIds.Add(processId));
            Client.useHotShard(new sailflow.data.HotShard.LifecycleHotShardRouter(Client));
            sailflow.data.HotShard.HotShardTableEnsurer.EnsureAll(Client);
        }
        ApplyFissionStart(builder.Build(), step);

        var exec = builder.Start();
        EnsureSuccess(exec, "start");
        CaptureStarted(exec, ctx, bizPk, "start");
        DumpFission(ctx);
    }

    void ExecuteStartByMessage(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var processId = string.IsNullOrWhiteSpace(ctx.Package.Process.ProcessId)
            ? ReadProcessMeta(File.ReadAllText(ctx.Package.ResolvedProcessFile)).ProcessId
            : ctx.Package.Process.ProcessId!.Trim();
        var version = string.IsNullOrWhiteSpace(ctx.Package.Process.Version) ? "1" : ctx.Package.Process.Version!.Trim();
        ctx.ProcessId = processId;
        ctx.Version = version;

        var topic = TryGetArg(step, "messageTopic") ?? TryGetArg(step, "topic");
        if (string.IsNullOrWhiteSpace(topic))
            throw new InvalidOperationException("startByMessage requires args.messageTopic.");

        var assignees = ResolveFirstHopAssignees(step, ctx, actor);
        var performers = ResolveFirstHopPerformers(processId, version, assignees)
            ?? throw new InvalidOperationException(
                "startByMessage requires NextActivityPerformers but first-hop activity could not be resolved.");
        var bizPk = string.IsNullOrWhiteSpace(ctx.Package.Seed.BusinessKey)
            ? Guid.NewGuid().ToString("N")
            : ctx.Package.Seed.BusinessKey!.Trim() + "-" + Guid.NewGuid().ToString("N")[..8];

        var builder = Client.CreateRunBuilder(actor.UserId, actor.UserName ?? actor.UserId)
            .UseMessageTopic(topic!)
            .UseBiz(bizPk, ResolveSeedBizChannel(ctx), bizName: "scenario")
            .NextStep(performers);
        ApplyConditions(builder, step, ctx);

        var exec = builder.StartByMessage();
        EnsureSuccess(exec, "startByMessage");
        CaptureStarted(exec, ctx, bizPk, "startByMessage");
        if (string.IsNullOrWhiteSpace(ctx.ProcessId))
            ctx.ProcessId = processId;
    }

    void ExecuteStartByTimer(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var processId = string.IsNullOrWhiteSpace(ctx.Package.Process.ProcessId)
            ? ReadProcessMeta(File.ReadAllText(ctx.Package.ResolvedProcessFile)).ProcessId
            : ctx.Package.Process.ProcessId!.Trim();
        var version = string.IsNullOrWhiteSpace(ctx.Package.Process.Version) ? "1" : ctx.Package.Process.Version!.Trim();
        var def = Client.ManagerFactory.Processes.GetByVersion(processId, version);
        if (def?.StartType != (byte)ProcessStartTypeEnum.Timer)
            throw new InvalidOperationException(
                $"startByTimer requires StartType=Timer after SetProcessTimerType; actual={def?.StartType}.");

        ExecuteStart(step, actor, ctx);
    }

    void ExecuteCopyto(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            throw new InvalidOperationException("copyto requires processInstanceId from start.");

        var targets = ResolveToActors(step, ctx);
        if (targets.Count == 0)
            throw new InvalidOperationException("copyto requires args.toActor or args.toActors.");

        string? taskId = null;
        string? taskName = null;
        try
        {
            var command = BuildTaskCommand(actor, ctx, allowPickAnyOpenTask: true);
            taskId = command.TaskId;
            var view = string.IsNullOrWhiteSpace(taskId) ? null : Wf.GetTaskView(taskId!);
            taskName = view?.ActivityName;
        }
        catch (InvalidOperationException)
        {
        }

        var now = DateTime.Now;
        var rows = targets.Select(t => new SailProcessCopytoEntity
        {
            UserId = t.UserId,
            UserName = t.UserName ?? t.UserId,
            StartUserId = actor.UserId,
            ProcessInstanceId = ctx.ProcessInstanceId!,
            ProcessId = ctx.ProcessId ?? "",
            ProcessName = "",
            BizPK = ctx.BizPK ?? "",
            TaskId = taskId ?? "",
            TaskName = taskName ?? "",
            CreatorId = actor.UserId,
            CreatorName = actor.UserName ?? actor.UserId,
            Reason = TryGetArg(step, "reason") ?? "",
            CreateTime = now
        });
        int n;
        using (var kit = Client.UseRunSQL())
        {
            kit.beginTransaction();
            try
            {
                n = new SailCopytoService(Client).CreateMany(kit, rows);
                kit.commit();
            }
            catch
            {
                try
                {
                    if (kit.InTransaction)
                        kit.rollback();
                }
                catch
                {
                }
                throw;
            }
        }
        if (n <= 0)
            throw new InvalidOperationException("copyto wrote 0 rows.");
        ctx.LogLines.Add($"copyto rows={n}");
    }

    void ExecuteSaveVariable(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            throw new InvalidOperationException("saveVariable requires processInstanceId from start.");

        var name = TryGetArg(step, "name");
        var value = TryGetArg(step, "value");
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException("saveVariable requires args.name and args.value.");

        Wf.SaveProcessVariable(new ProcessVariableEntity
        {
            ProcessInstanceId = ctx.ProcessInstanceId,
            ProcessId = ctx.ProcessId,
            BizPK = ctx.BizPK,
            VariableScope = ProcessVariableScopeEnum.Process.ToString(),
            Name = name,
            Value = value
        });
    }

    static void CaptureStarted(WfExecutedResult exec, RunContext ctx, string bizPk, string verb)
    {
        if (string.IsNullOrWhiteSpace(exec.ProcessInstanceIdStarted))
            throw new InvalidOperationException($"{verb} succeeded but ProcessInstanceIdStarted is empty.");
        ctx.ProcessInstanceId = exec.ProcessInstanceIdStarted;
        ctx.BizPK = bizPk;
    }

    void ExecuteApprove(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var command = BuildTaskCommand(actor, ctx);
        MergeConditions(command, step, ctx);
        command.NextActivityPerformers = ResolveNextPerformers(command, step, ctx);
        ApplyItemDecisions(command, step);
        if (ctx.Package.Tags.Contains("fission-audit") && IsTruthyArg(step, "failSplitHook"))
            Log.FailSplitInstance = ctx.ProcessInstanceId;
        try
        {
            var exec = Client.CreateRunBuilder(command).Run();
            EnsureSuccess(exec, "approve");
        }
        finally
        {
            Log.FailSplitInstance = null;
        }
        DumpFission(ctx);
        if (IsTruthyArg(step, "fissionArchive"))
        {
            var service = new sailflow.data.Lifecycle.ProcessArchiveService(Client);
            var instance = Wf.GetProcessInstance(ctx.ProcessInstanceId!);
            if (!service.ArchiveOne(ctx.ProcessInstanceId!)) throw new InvalidOperationException("Archive failed");
            using var kit = Client.UseRunSQL();
            var year = instance.EndedDateTime.Value.Year;
            var table = Client.DataLifecycleOptions.FormatHistTableName("fission_item", year);
            var items = Client.Storages.GetRequired<sailflow.storage.IFissionItemStorage>()
                .ListByProcessInstance(kit, ctx.ProcessInstanceId!, table);
            var decisions = Client.Storages.GetRequired<sailflow.storage.IFissionDecisionStorage>().ListByProcessInstance(
                kit, ctx.ProcessInstanceId!, Client.DataLifecycleOptions.FormatHistTableName("fission_decision", year));
            var hot = Client.Storages.GetRequired<sailflow.storage.IFissionItemStorage>().ListByProcessInstance(
                kit, ctx.ProcessInstanceId!, Client.HotShard.ResolveFissionItemTable(instance.ProcessId));
            ctx.LogLines.Add($"archive:items={items.Count}:decisions={decisions.Count}:hot={hot.Count}");
        }
    }

    void ExecuteSignForward(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var command = BuildTaskCommand(actor, ctx);
        var view = Wf.GetTaskView(command.TaskId!)
                   ?? throw new InvalidOperationException($"TaskView not found: {command.TaskId}");
        if (string.IsNullOrWhiteSpace(view.ActivityId))
            throw new InvalidOperationException("signForward requires ActivityId on current task.");

        var mode = TryGetArg(step, "mode") ?? "SignForwardBefore";
        command.ControlParameterSheet ??= new ControlParameterSheet();
        command.ControlParameterSheet.SignForwardType = mode;

        var signers = ResolveToActors(step, ctx);
        if (signers.Count == 0)
            throw new InvalidOperationException("signForward requires args.toActor or args.toActors.");

        var list = new PerformerList();
        foreach (var s in signers)
            list.Add(ToPerformer(s));

        command.NextActivityPerformers = new Dictionary<string, PerformerList>(StringComparer.Ordinal)
        {
            [view.ActivityId!] = list
        };

        var exec = Client.CreateRunBuilder(command).SignForward();
        EnsureSuccess(exec, "signForward");
    }

    void ExecuteSendBack(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var command = BuildTaskCommand(actor, ctx);
        var targetAct = TryGetArg(step, "targetActivityId") ?? TryGetArg(step, "toActivity");
        if (!string.IsNullOrWhiteSpace(targetAct))
        {
            var backTo = TryResolveNextAssignee(step, ctx) ?? actor;
            command.NextActivityPerformers = new Dictionary<string, PerformerList>
            {
                [targetAct!] = new PerformerList
                {
                    ToPerformer(backTo)
                }
            };
        }
        else
        {
            // 退回上一节点：Traced
            command.NextPerformerType = NextPerformerIntTypeEnum.Traced;
        }

        ApplyCancelBrothers(command, step);
        ApplyItemDecisions(command, step);

        var exec = Client.CreateRunBuilder(command).SendBack();
        EnsureSuccess(exec, "sendBack");
        DumpFission(ctx);
    }

    void ExecuteResend(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var command = BuildTaskCommand(actor, ctx);
        if (IsTruthyArg(step, "recreateMultipleInstance")
            || IsTruthyArg(step, "recreatedMultipleInstanceWhenResending"))
        {
            command.ControlParameterSheet ??= new ControlParameterSheet();
            command.ControlParameterSheet.RecreatedMultipleInstanceWhenResending = 1;
            MergeConditions(command, step, ctx);
            command.NextActivityPerformers = ResolveNextPerformers(command, step, ctx);
        }

        ApplyItemDecisions(command, step);
        var exec = Client.CreateRunBuilder(command).Resend();
        EnsureSuccess(exec, "resend");
        DumpFission(ctx);
    }

    void ExecuteTaskVerb(
        ScenarioStep step,
        ScenarioActor actor,
        RunContext ctx,
        Func<RunBuilder, WfExecutedResult> invoke,
        string verbName,
        bool allowPickAnyOpenTask = false)
    {
        _ = step;
        var command = BuildTaskCommand(actor, ctx, allowPickAnyOpenTask);
        var exec = invoke(Client.CreateRunBuilder(command));
        EnsureSuccess(exec, verbName);
    }

    /// <summary>
    /// 转办/沟通/改派/减签等：目标人写入当前活动键下的 NextActivityPerformers（引擎 Flatten 任意键）。
    /// </summary>
    void ExecuteAssigneeTargets(
        ScenarioStep step,
        ScenarioActor actor,
        RunContext ctx,
        Func<RunBuilder, WfExecutedResult> invoke,
        string verbName,
        bool adminOps = false,
        bool allowPickAnyOpenTask = false)
    {
        var command = BuildTaskCommand(actor, ctx, allowPickAnyOpenTask);
        if (adminOps || IsTruthyArg(step, "adminOps"))
            command.ElevateAdminOps();

        var targets = ResolveToActors(step, ctx);
        if (targets.Count == 0)
            throw new InvalidOperationException($"{verbName} requires args.toActor or args.toActors.");

        var view = Wf.GetTaskView(command.TaskId!)
                   ?? throw new InvalidOperationException($"TaskView not found: {command.TaskId}");
        if (string.IsNullOrWhiteSpace(view.ActivityId))
            throw new InvalidOperationException($"{verbName} requires ActivityId on current task.");

        var list = new PerformerList();
        foreach (var t in targets)
            list.Add(ToPerformer(t));

        command.NextActivityPerformers = new Dictionary<string, PerformerList>(StringComparer.Ordinal)
        {
            [view.ActivityId!] = list
        };

        var exec = invoke(Client.CreateRunBuilder(command));
        EnsureSuccess(exec, verbName);
    }

    /// <summary>实例级命令：Cancel/Resume 等；有打开待办则附带 TaskId。</summary>
    void ExecuteReject(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var command = BuildTaskCommand(actor, ctx);
        var mode = TryGetArg(step, "rejectMode") ?? TryGetArg(step, "mode");
        var returnId = TryGetArg(step, "rejectReturnActivityId")
                       ?? TryGetArg(step, "returnActivityId")
                       ?? TryGetArg(step, "toActivity");
        if (!string.IsNullOrWhiteSpace(mode) || !string.IsNullOrWhiteSpace(returnId))
        {
            command.ControlParameterSheet ??= new ControlParameterSheet();
            if (!string.IsNullOrWhiteSpace(mode))
                command.ControlParameterSheet.RejectMode = mode;
            if (!string.IsNullOrWhiteSpace(returnId))
                command.ControlParameterSheet.RejectReturnActivityId = returnId;
        }

        ApplyCancelBrothers(command, step);
        ApplyItemDecisions(command, step);

        var exec = Client.CreateRunBuilder(command).Reject();
        EnsureSuccess(exec, "reject");
        DumpFission(ctx);
    }

    static void ApplyCancelBrothers(FlowCommandContext command, ScenarioStep step)
    {
        if (!IsTruthyArg(step, "cancelBrothers") && !IsTruthyArg(step, "isCancellingBrothersNode"))
            return;
        command.ControlParameterSheet ??= new ControlParameterSheet();
        command.ControlParameterSheet.IsCancellingBrothersNode = 1;
    }

    void ExecuteWithdraw(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        _ = step;
        var command = BuildCompletedTaskCommand(actor, ctx);
        var exec = Client.CreateRunBuilder(command).Withdraw();
        EnsureSuccess(exec, "withdraw");
        DumpFission(ctx);
    }

    void ExecuteJump(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var command = BuildTaskCommand(actor, ctx, allowPickAnyOpenTask: true);
        command.ElevateAdminOps();

        var optionRaw = TryGetArg(step, "jumpOption") ?? "Default";
        if (!Enum.TryParse<JumpOptionEnum>(optionRaw, ignoreCase: true, out var jumpOption))
            jumpOption = JumpOptionEnum.Default;

        if (jumpOption == JumpOptionEnum.Default)
        {
            var targetAct = TryGetArg(step, "toActivity") ?? TryGetArg(step, "targetActivityId");
            if (string.IsNullOrWhiteSpace(targetAct))
                throw new InvalidOperationException("jump requires args.toActivity (or jumpOption Startup|End).");

            var assignee = TryResolveNextAssignee(step, ctx) ?? actor;
            command.NextActivityPerformers = new Dictionary<string, PerformerList>(StringComparer.Ordinal)
            {
                [targetAct!] = new PerformerList { ToPerformer(assignee) }
            };
        }

        ApplyItemDecisions(command, step);
        var exec = Client.CreateRunBuilder(command).Jump(jumpOption);
        EnsureSuccess(exec, "jump");
        DumpFission(ctx);
    }

    void ExecuteClose(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        _ = step;
        FlowCommandContext command;
        try
        {
            command = BuildTaskCommand(actor, ctx, allowPickAnyOpenTask: true);
        }
        catch (InvalidOperationException)
        {
            command = new FlowCommandContext
            {
                UserId = actor.UserId,
                UserName = actor.UserName ?? actor.UserId,
                ProcessInstanceId = ctx.ProcessInstanceId,
                ProcessId = ctx.ProcessId,
                Version = ctx.Version,
                BizChannel = ResolveSeedBizChannel(ctx),
                BizPK = ctx.BizPK ?? ctx.ProcessInstanceId
            };
        }

        var exec = Client.CreateRunBuilder(command).Close();
        EnsureSuccess(exec, "close");
    }

    void ExecuteRevise(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var command = BuildTaskCommand(actor, ctx);
        MergeConditions(command, step, ctx);
        command.NextActivityPerformers = ResolveNextPerformers(command, step, ctx);
        var exec = Client.CreateRunBuilder(command).Revise();
        EnsureSuccess(exec, "revise");
    }

    void ExecuteReverse(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        _ = step;
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            throw new InvalidOperationException("reverse requires processInstanceId from start.");

        var command = new FlowCommandContext
        {
            UserId = actor.UserId,
            UserName = actor.UserName ?? actor.UserId,
            ProcessInstanceId = ctx.ProcessInstanceId,
            ProcessId = ctx.ProcessId,
            Version = ctx.Version,
            BizChannel = ResolveSeedBizChannel(ctx),
            BizPK = ctx.BizPK ?? ctx.ProcessInstanceId
        };
        var exec = Client.CreateRunBuilder(command).Reverse();
        EnsureSuccess(exec, "reverse");
    }

    void ExecuteRunAuto(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            throw new InvalidOperationException("runAuto requires processInstanceId from start.");

        var waiting = FindWaitingAutoActivity(ctx.ProcessInstanceId!, ctx.BizPK)
                      ?? throw new InvalidOperationException(
                          $"runAuto: no waiting auto/catch activity on processInstanceId={ctx.ProcessInstanceId}");

        var command = new FlowCommandContext
        {
            UserId = actor.UserId,
            UserName = actor.UserName ?? actor.UserId,
            ProcessInstanceId = waiting.ProcessInstanceId ?? ctx.ProcessInstanceId,
            ProcessId = ctx.ProcessId,
            Version = ctx.Version,
            ActivityInstanceId = waiting.ActivityInstanceId,
            BizChannel = ResolveSeedBizChannel(ctx),
            BizPK = ctx.BizPK ?? ctx.ProcessInstanceId
        };
        MergeConditions(command, step, ctx);
        command.NextActivityPerformers = ResolveNextPerformers(command, step, ctx);
        if (!HasAnyPerformer(command.NextActivityPerformers)
            && !string.IsNullOrWhiteSpace(waiting.NextStepPerformers))
        {
            var stored = NextStepUtility.DeserializeNextStepPerformers(
                waiting.NextStepPerformers, Client.JsonSerializer);
            if (stored is { Count: > 0 })
                command.NextActivityPerformers = stored;
        }

        var exec = Client.CreateRunBuilder(command).RunAuto();
        EnsureSuccess(exec, "runAuto");
    }

    /// <summary>
    /// 走引擎 MessageDelegateService.ConsumeMessage（模拟 MQ 投递后消费），
    /// 与 runAuto 直调区分：须组装 MessageRunnerView JSON。
    /// </summary>
    void ExecuteConsumeMessage(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            throw new InvalidOperationException("consumeMessage requires processInstanceId from start.");

        var waiting = FindWaitingAutoActivity(ctx.ProcessInstanceId!, ctx.BizPK)
                      ?? throw new InvalidOperationException(
                          $"consumeMessage: no waiting message-catch activity on processInstanceId={ctx.ProcessInstanceId}");

        var processId = string.IsNullOrWhiteSpace(waiting.ProcessId) ? ctx.ProcessId : waiting.ProcessId;
        var version = string.IsNullOrWhiteSpace(ctx.Version) ? "1" : ctx.Version;
        if (string.IsNullOrWhiteSpace(processId))
            throw new InvalidOperationException("consumeMessage requires processId.");

        var processEntity = Client.ManagerFactory.Processes.GetByVersion(processId!, version!)
            ?? throw new InvalidOperationException($"consumeMessage: process not found {processId}/{version}");
        var model = Client.ProcessModelFactory.CreateByProcess(processEntity)
            ?? throw new InvalidOperationException("consumeMessage: process model load failed.");
        var activity = model.GetActivity(waiting.ActivityCode ?? waiting.ActivityId)
            ?? throw new InvalidOperationException(
                $"consumeMessage: activity not found id={waiting.ActivityId}");
        if (activity.TriggerDetail?.TriggerType != TriggerTypeEnum.Message
            || activity.TriggerDetail.MessageDirection != MessageDirectionEnum.Catch)
            throw new InvalidOperationException(
                $"consumeMessage: waiting activity is not message catch ({activity.ActivityId}).");

        var topic = TryGetArg(step, "messageTopic")
                    ?? TryGetArg(step, "topic")
                    ?? activity.TriggerDetail.Expression;
        if (string.IsNullOrWhiteSpace(topic))
            throw new InvalidOperationException("consumeMessage requires args.messageTopic or catch Expression.");

        var command = new FlowCommandContext
        {
            MessageTopic = topic,
            UserId = actor.UserId,
            UserName = actor.UserName ?? actor.UserId,
            BizChannel = waiting.BizChannel ?? ResolveSeedBizChannel(ctx),
            BizPK = waiting.BizPK ?? ctx.BizPK ?? ctx.ProcessInstanceId,
            BizCode = waiting.BizCode ?? "scenario"
        };
        var runner = new MessageRunnerView
        {
            ProcessEntity = processEntity,
            ActivityEntity = activity,
            CommandContext = command
        };
        var line = Client.JsonSerializer.Serialize(runner);
        var result = new MessageDelegateService(Client).ConsumeMessage(
            new MessageEntity(topic!, line, "scenario-consume-message"));
        if (result.Status != MessageConsumedStatus.Success)
            throw new InvalidOperationException(
                $"consumeMessage failed: {result.Status} {result.Message}");

        var logLine = $"mq:consume topic={topic!.Trim()}";
        Log.Append(logLine);
        ctx.LogLines.Add(logLine);
    }

    /// <summary>
    /// 走引擎 SignalDelegateService.ConsumeSignal（广播订阅 JobInfo 后拉起），
    /// 用于信号开始：须先在 sf_job_detail 有 Topic+Subscribed 作业行。
    /// </summary>
    void ExecuteConsumeSignal(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var topic = TryGetArg(step, "signalTopic")
                    ?? TryGetArg(step, "messageTopic")
                    ?? TryGetArg(step, "topic");
        if (string.IsNullOrWhiteSpace(topic))
            throw new InvalidOperationException("consumeSignal requires args.signalTopic.");

        EnsureSignalStartJobSubscribed(ctx, topic!);

        var processId = string.IsNullOrWhiteSpace(ctx.Package.Process.ProcessId)
            ? ReadProcessMeta(File.ReadAllText(ctx.Package.ResolvedProcessFile)).ProcessId
            : ctx.Package.Process.ProcessId!.Trim();
        var version = string.IsNullOrWhiteSpace(ctx.Package.Process.Version) ? "1" : ctx.Package.Process.Version!.Trim();
        ctx.ProcessId = processId;
        ctx.Version = version;

        var assignees = ResolveFirstHopAssignees(step, ctx, actor);
        var performers = ResolveFirstHopPerformers(processId, version, assignees);
        var bizPk = string.IsNullOrWhiteSpace(ctx.Package.Seed.BusinessKey)
            ? Guid.NewGuid().ToString("N")
            : ctx.Package.Seed.BusinessKey!.Trim() + "-" + Guid.NewGuid().ToString("N")[..8];

        var command = new FlowCommandContext
        {
            MessageTopic = topic,
            UserId = actor.UserId,
            UserName = actor.UserName ?? actor.UserId,
            BizChannel = ResolveSeedBizChannel(ctx),
            BizPK = bizPk,
            BizCode = "scenario",
            NextActivityPerformers = performers
        };
        var runner = new SignalRunnerView { CommandContext = command };
        var line = Client.JsonSerializer.Serialize(runner);
        var results = new SignalDelegateService(Client).ConsumeSignal(
            new SignalEntity(topic!, line, "scenario-consume-signal"));
        if (results is null || results.Count == 0)
            throw new InvalidOperationException("consumeSignal: no job subscribed for topic (sf_job_detail).");
        foreach (var r in results)
        {
            if (r.Status is SignalConsumedStatus.Exception or SignalConsumedStatus.Failed)
                throw new InvalidOperationException($"consumeSignal failed: {r.Status} {r.Message}");
        }

        // ConsumeSignal→StartProcess 不经 RunBuilder，按 BizPK 回填实例
        var pi = Client.ManagerFactory.ProcessInstances.GetProcessInstanceLatest(bizPk, processId, version)
                 ?? throw new InvalidOperationException(
                     $"consumeSignal: process instance not found after start bizPk={bizPk}");
        ctx.ProcessInstanceId = pi.ProcessInstanceId;
        ctx.BizPK = bizPk;
        var logLine = $"mq:consume topic={topic!.Trim()}";
        Log.Append(logLine);
        ctx.LogLines.Add(logLine);
    }

    void EnsureSignalStartJobSubscribed(RunContext ctx, string topic)
    {
        var processId = string.IsNullOrWhiteSpace(ctx.Package.Process.ProcessId)
            ? ReadProcessMeta(File.ReadAllText(ctx.Package.ResolvedProcessFile)).ProcessId
            : ctx.Package.Process.ProcessId!.Trim();
        var version = string.IsNullOrWhiteSpace(ctx.Package.Process.Version) ? "1" : ctx.Package.Process.Version!.Trim();
        var existing = Client.ManagerFactory.JobInfos.GetJobSubscribedByTopic(topic);
        if (existing.Any(j => string.Equals(j.ProcessId, processId, StringComparison.OrdinalIgnoreCase)))
            return;

        var processEntity = Client.ManagerFactory.Processes.GetByVersion(processId, version)
            ?? throw new InvalidOperationException($"consumeSignal: process not found {processId}/{version}");
        var model = Client.ProcessModelFactory.CreateByProcess(processEntity)
            ?? throw new InvalidOperationException("consumeSignal: process model load failed.");
        var start = model.GetStartActivity()
            ?? throw new InvalidOperationException("consumeSignal: start activity missing.");
        if (start.TriggerDetail?.TriggerType != TriggerTypeEnum.Signal
            || start.TriggerDetail.MessageDirection != MessageDirectionEnum.Catch)
            throw new InvalidOperationException("consumeSignal job seed requires signal-start catch.");

        using var kit = Client.UseRunSQL();
        kit.insert(new JobInfoEntity
        {
            JobInfoId = Guid.NewGuid().ToString("N"),
            JobName = "scenario-signal-start",
            Topic = topic,
            ProcessId = processId,
            ProcessName = processEntity.ProcessName,
            Version = version,
            ActivityId = start.ActivityId,
            ActivityName = start.ActivityName,
            ActivityType = ActivityTypeEnum.StartNode.ToString(),
            TriggerType = TriggerTypeEnum.Signal.ToString(),
            MessageDirection = MessageDirectionEnum.Catch.ToString(),
            JobStatus = "Subscribed",
            CreatedDateTime = DateTime.Now,
            CreatedUserId = "scenario",
            CreatedUserName = "scenario"
        });
    }

    static bool HasAnyPerformer(IDictionary<string, PerformerList>? map)
    {
        if (map is null || map.Count == 0)
            return false;
        foreach (var list in map.Values)
        {
            if (list is { Count: > 0 })
                return true;
        }

        return false;
    }

    ActivityInstanceEntity? FindWaitingAutoActivity(string processInstanceId, string? bizPk)
    {
        foreach (var piId in ResolveRelatedProcessInstanceIds(processInstanceId, bizPk))
        {
            var activities = Wf.GetActivityInstanceList(piId) ?? Array.Empty<ActivityInstanceEntity>();
            foreach (var ai in activities)
            {
                if (ai is null || string.IsNullOrWhiteSpace(ai.ActivityInstanceId))
                    continue;
                if (ai.ActivityState is not ((short)ActivityStateEnum.Ready or (short)ActivityStateEnum.Running))
                    continue;
                if (ai.ActivityType is (short)ActivityTypeEnum.IntermediateNode
                    or (short)ActivityTypeEnum.ServiceNode
                    or (short)ActivityTypeEnum.AIServiceNode
                    or (short)ActivityTypeEnum.ScriptNode)
                    return ai;
            }
        }

        return null;
    }

    void ExecuteInstanceVerb(
        ScenarioStep step,
        ScenarioActor actor,
        RunContext ctx,
        Func<RunBuilder, WfExecutedResult> invoke,
        string verbName)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            throw new InvalidOperationException($"{verbName} requires processInstanceId from start.");

        var command = new FlowCommandContext
        {
            UserId = actor.UserId,
            UserName = actor.UserName ?? actor.UserId,
            ProcessInstanceId = ctx.ProcessInstanceId,
            ProcessId = ctx.ProcessId,
            Version = ctx.Version,
            BizChannel = ResolveSeedBizChannel(ctx),
            BizPK = ctx.BizPK ?? ctx.ProcessInstanceId
        };

        try
        {
            var taskCmd = BuildTaskCommand(actor, ctx, allowPickAnyOpenTask: true);
            command.TaskId = taskCmd.TaskId;
            command.ActivityInstanceId = taskCmd.ActivityInstanceId;
            if (!string.IsNullOrWhiteSpace(taskCmd.ProcessId))
                command.ProcessId = taskCmd.ProcessId;
            if (!string.IsNullOrWhiteSpace(taskCmd.BizPK))
                command.BizPK = taskCmd.BizPK;
        }
        catch (InvalidOperationException)
        {
            // 挂起后可能无打开待办；Cancel/Resume 仍可按 PI 执行
        }

        if (IsTruthyArg(step, "viaManager"))
        {
            if (IsTruthyArg(step, "omitInstanceId"))
                command.ProcessInstanceId = null;
            if (IsTruthyArg(step, "failLifecycleHook"))
                Log.FailLifecycleInstance = ctx.ProcessInstanceId;
            try
            {
                var manager = Client.ManagerFactory.ProcessInstances;
                var ok = verbName switch
                {
                    "cancel" => manager.Cancel(command),
                    "discard" => manager.Discard(command),
                    "terminate" => manager.Terminate(command),
                    _ => throw new InvalidOperationException($"Unsupported manager verb {verbName}")
                };
                if (!ok) throw new InvalidOperationException($"{verbName} returned false.");
            }
            finally
            {
                Log.FailLifecycleInstance = null;
            }
            return;
        }

        var exec = invoke(Client.CreateRunBuilder(command));
        EnsureSuccess(exec, verbName);
    }

    FlowCommandContext BuildTaskCommand(
        ScenarioActor actor,
        RunContext ctx,
        bool allowPickAnyOpenTask = false)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            throw new InvalidOperationException("task verb requires processInstanceId from start.");

        var open = ListOpenTasks(ctx.ProcessInstanceId!, ctx.BizPK);
        var mine = open
            .Where(t => string.Equals(t.UserId, actor.UserId, StringComparison.OrdinalIgnoreCase))
            .ToList();
        // 嵌套子流程：同人可能同时有 SubProcess 壳待办与子内 Task；优先子内 Task/MultiSign
        var task = PreferWorkItemTask(mine);
        if (task is null && allowPickAnyOpenTask)
            task = PreferWorkItemTask(open) ?? open.FirstOrDefault();
        if (task is null)
            throw new InvalidOperationException(
                $"No open task for actor={actor.UserId} processInstanceId={ctx.ProcessInstanceId}; open=[{string.Join(",", open.Select(t => $"{t.UserId}:{t.ActivityId}"))}]");

        var view = Wf.GetTaskView(task.TaskId)
                   ?? throw new InvalidOperationException($"TaskView not found: {task.TaskId}");

        return CommandFromTaskView(actor, ctx, view);
    }

    FlowCommandContext BuildCompletedTaskCommand(ScenarioActor actor, RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            throw new InvalidOperationException("withdraw requires processInstanceId from start.");

        OpenTaskInfo? found = null;
        foreach (var piId in ResolveRelatedProcessInstanceIds(ctx.ProcessInstanceId!, ctx.BizPK))
        {
            var activities = Wf.GetActivityInstanceList(piId) ?? Array.Empty<ActivityInstanceEntity>();
            foreach (var ai in activities)
            {
                if (ai is null || string.IsNullOrWhiteSpace(ai.ActivityInstanceId))
                    continue;
                var tasks = Client.ManagerFactory.Tasks.GetTaskListByActivity(piId, ai.ActivityInstanceId) ?? [];
                foreach (var t in tasks)
                {
                    if (t.TaskState != (short)TaskStateEnum.Completed)
                        continue;
                    if (!string.Equals(t.SignId, actor.UserId, StringComparison.OrdinalIgnoreCase))
                        continue;
                    found = new OpenTaskInfo
                    {
                        TaskId = t.TaskId,
                        UserId = t.SignId,
                        UserName = t.SignName,
                        ActivityId = ai.ActivityId,
                        TaskState = t.TaskState ?? 0,
                        ActivityType = ai.ActivityType ?? 0
                    };
                }
            }
        }

        if (found is null)
            throw new InvalidOperationException(
                $"No completed task for actor={actor.UserId} processInstanceId={ctx.ProcessInstanceId}");

        var view = Wf.GetTaskView(found.TaskId)
                   ?? throw new InvalidOperationException($"TaskView not found: {found.TaskId}");
        return CommandFromTaskView(actor, ctx, view);
    }

    FlowCommandContext CommandFromTaskView(ScenarioActor actor, RunContext ctx, TaskViewEntity view)
        => new()
        {
            UserId = actor.UserId,
            UserName = actor.UserName ?? actor.UserId,
            TaskId = view.TaskId,
            ProcessId = view.ProcessId,
            Version = string.IsNullOrWhiteSpace(view.Version) ? ctx.Version : view.Version,
            ProcessInstanceId = view.ProcessInstanceId,
            ActivityInstanceId = view.ActivityInstanceId,
            BizChannel = string.IsNullOrWhiteSpace(view.BizChannel) ? ResolveSeedBizChannel(ctx) : view.BizChannel,
            BizPK = string.IsNullOrWhiteSpace(view.BizPK)
                ? (ctx.BizPK ?? view.ProcessInstanceId)
                : view.BizPK
        };

    static bool IsTruthyArg(ScenarioStep step, string name)
    {
        var raw = TryGetArg(step, name);
        if (string.IsNullOrWhiteSpace(raw))
            return false;
        return raw is "1" or "true" or "True" or "yes" or "YES";
    }

    IDictionary<string, PerformerList>? ResolveFirstHopPerformers(
        string processId, string version, IReadOnlyList<ScenarioActor> assignees)
    {
        if (assignees.Count == 0)
            return null;

        // GetAllTaskActivityList 含 MultiSignNode；GetTaskActivityList 仅 TaskNode
        string? activityId = Wf.GetAllTaskActivityList(processId, version)
            ?.FirstOrDefault(a => !string.IsNullOrWhiteSpace(a?.ActivityId))
            ?.ActivityId;
        if (string.IsNullOrWhiteSpace(activityId))
        {
            activityId = Wf.GetTaskActivityList(processId, version)
                ?.FirstOrDefault(a => !string.IsNullOrWhiteSpace(a?.ActivityId))
                ?.ActivityId;
        }

        if (string.IsNullOrWhiteSpace(activityId))
            return null;

        var list = new PerformerList();
        foreach (var a in assignees)
            list.Add(ToPerformer(a));
        var map = new Dictionary<string, PerformerList>
        {
            [activityId!] = list
        };

        // 开始后首跳若是 Service/Script 等自动节点，运行时按 NextActivityPerformers 键过滤；
        // 办理人仍挂在其后的人工岗，自动节点键复用同一批人以免被裁掉。
        var model = Client.ProcessModelFactory.CreateByProcess(processId, version);
        var start = model.GetStartActivity();
        if (start != null)
        {
            foreach (var tran in model.GetForwardTransitionList(start.ActivityId) ?? [])
            {
                var hopId = tran?.ToActivity?.ActivityId;
                if (!string.IsNullOrWhiteSpace(hopId) && !map.ContainsKey(hopId!))
                    map[hopId!] = list;
            }
        }

        return map;
    }

    IDictionary<string, PerformerList> ResolveNextPerformers(
        FlowCommandContext context,
        ScenarioStep step,
        RunContext ctx)
    {
        var byActivity = TryResolveNextAssigneesByActivity(step, ctx);
        var single = TryResolveNextAssignee(step, ctx);
        var pool = ResolveToActors(step, ctx);
        var poolIndex = 0;
        var map = new Dictionary<string, PerformerList>(StringComparer.Ordinal);
        IList<NodeView>? next = null;
        try
        {
            next = Wf.GetNextActivityTree(context, context.Conditions);
        }
        catch
        {
            /* fall through */
        }

        if (next is not null)
        {
            var peopleNodes = next
                .Where(n => n is not null
                            && !string.IsNullOrWhiteSpace(n.ActivityId)
                            && n.ActivityType is ActivityTypeEnum.TaskNode
                                or ActivityTypeEnum.MultiSignNode
                                or ActivityTypeEnum.SubProcessNode)
                .ToList();
            var assignWholePool = pool.Count > 1 && peopleNodes.Count == 1 && byActivity.Count == 0 && single is null;

            foreach (var node in next)
            {
                if (string.IsNullOrWhiteSpace(node?.ActivityId))
                    continue;
                var needsPeople = node.ActivityType is ActivityTypeEnum.TaskNode
                    or ActivityTypeEnum.MultiSignNode
                    or ActivityTypeEnum.SubProcessNode;
                if (!needsPeople)
                {
                    map[node.ActivityId!] = new PerformerList();
                    continue;
                }

                if (TryGetMappedActors(byActivity, node, out var mappedActors))
                {
                    map[node.ActivityId!] = ToPerformerList(mappedActors);
                    continue;
                }

                if (assignWholePool)
                {
                    map[node.ActivityId!] = ToPerformerList(pool);
                    continue;
                }

                ScenarioActor? assignee = null;
                if (single is not null)
                    assignee = single;
                else if (poolIndex < pool.Count)
                    assignee = pool[poolIndex++];

                // 未点名仍须写入下一跳键：引擎用 NextActivityPerformers.ContainsKey 决定是否走该出口。
                // 空名单留给 Fixed / ProcessRelative / BusinessCallback 等设计期 Resolve 取人。
                if (assignee is null)
                {
                    map[node.ActivityId!] = new PerformerList();
                    continue;
                }
                map[node.ActivityId!] = new PerformerList { ToPerformer(assignee) };
            }
        }

        // ApprovalOr 办结前树可能 Waiting；nextAssignees 仍须写入办理人袋
        foreach (var (activityKey, mapped) in byActivity)
        {
            if (string.IsNullOrWhiteSpace(activityKey) || map.ContainsKey(activityKey))
                continue;
            map[activityKey] = ToPerformerList(mapped);
        }

        if (map.Count == 0)
            map["EndEvent_1"] = new PerformerList();
        return map;
    }

    /// <summary>args.nextAssignees: { "UserTask_A": "actorKey" | ["a","b"], ... }（键可为 ActivityId 或 code）。</summary>
    static Dictionary<string, List<ScenarioActor>> TryResolveNextAssigneesByActivity(ScenarioStep step, RunContext ctx)
    {
        var map = new Dictionary<string, List<ScenarioActor>>(StringComparer.OrdinalIgnoreCase);
        if (step.Args is null
            || !step.Args.TryGetValue("nextAssignees", out var el)
            || el.ValueKind != System.Text.Json.JsonValueKind.Object)
            return map;

        foreach (var p in el.EnumerateObject())
        {
            var actors = new List<ScenarioActor>();
            if (p.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                foreach (var item in p.Value.EnumerateArray())
                    actors.Add(ResolveActorEntry(ctx, item));
            }
            else
            {
                var key = p.Value.ValueKind == System.Text.Json.JsonValueKind.String
                    ? p.Value.GetString()
                    : p.Value.ToString();
                if (!string.IsNullOrWhiteSpace(key))
                    actors.Add(ResolveActor(ctx, key!));
            }

            if (actors.Count > 0)
                map[p.Name] = actors;
        }

        return map;
    }

    static bool TryGetMappedActors(
        Dictionary<string, List<ScenarioActor>> byActivity,
        NodeView node,
        out List<ScenarioActor> actors)
    {
        if (byActivity.TryGetValue(node.ActivityId!, out actors!) && actors.Count > 0)
            return true;
        if (!string.IsNullOrWhiteSpace(node.ActivityCode)
            && byActivity.TryGetValue(node.ActivityCode!, out actors!)
            && actors.Count > 0)
            return true;
        actors = [];
        return false;
    }

    static PerformerList ToPerformerList(IEnumerable<ScenarioActor> actors)
    {
        var list = new PerformerList();
        foreach (var a in actors)
            list.Add(ToPerformer(a));
        return list;
    }

    List<string> ListTrackVerbs(RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId)
            || string.IsNullOrWhiteSpace(ctx.ProcessId)
            || string.IsNullOrWhiteSpace(ctx.BizPK))
            return [];

        try
        {
            var tracks = Client.ManagerFactory.Transitions
                .GetTransitionInstanceListByProcessInstance(ctx.BizPK!, ctx.ProcessId!, ctx.ProcessInstanceId!)
                ?.OrderBy(t => t.CreatedDateTime)
                .ThenBy(t => t.TrackId)
                .ToList()
                ?? [];

            var verbs = new List<string>();
            foreach (var t in tracks)
            {
                if (!TrackKinds.IsGraphTrack(t) || t.TransitionType is not byte tt)
                    continue;
                verbs.Add(((TransitionTypeEnum)tt).ToString().ToLowerInvariant());
            }

            return verbs;
        }
        catch
        {
            return [];
        }
    }

    List<string> ListCommandTrackVerbs(RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId)
            || string.IsNullOrWhiteSpace(ctx.ProcessId)
            || string.IsNullOrWhiteSpace(ctx.BizPK))
            return [];

        try
        {
            var tracks = Client.ManagerFactory.Transitions
                .GetTransitionInstanceListByProcessInstance(ctx.BizPK!, ctx.ProcessId!, ctx.ProcessInstanceId!)
                ?.OrderBy(t => t.CreatedDateTime)
                .ThenBy(t => t.TrackId)
                .ToList()
                ?? [];

            var verbs = new List<string>();
            foreach (var t in tracks)
            {
                if (t == null || TrackKinds.IsGraphTrack(t))
                    continue;
                var kind = string.IsNullOrWhiteSpace(t.TrackKind) ? "transition" : t.TrackKind.Trim().ToLowerInvariant();
                var verb = string.IsNullOrWhiteSpace(t.VerbId) ? "" : t.VerbId.Trim().ToLowerInvariant();
                verbs.Add(string.IsNullOrEmpty(verb) ? kind : kind + ":" + verb);
            }

            return verbs;
        }
        catch
        {
            return [];
        }
    }

    List<string> ListInvalidForwardFrom(RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId)
            || string.IsNullOrWhiteSpace(ctx.ProcessId)
            || string.IsNullOrWhiteSpace(ctx.BizPK))
            return [];

        try
        {
            var tracks = Client.ManagerFactory.Transitions
                .GetTransitionInstanceListByProcessInstance(ctx.BizPK!, ctx.ProcessId!, ctx.ProcessInstanceId!)
                ?? [];
            var ids = new List<string>();
            foreach (var t in tracks)
            {
                if (t == null || t.RecordStatusInvalid != 1 || !TrackKinds.IsGraphTrack(t))
                    continue;
                if (t.TransitionType is not byte tt)
                    continue;
                if (tt != (byte)TransitionTypeEnum.Forward && tt != (byte)TransitionTypeEnum.Loop)
                    continue;
                if (!string.IsNullOrWhiteSpace(t.FromActId))
                    ids.Add(t.FromActId);
            }

            return ids;
        }
        catch
        {
            return [];
        }
    }

    List<string> ListInvalidRunFrom(RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId)
            || string.IsNullOrWhiteSpace(ctx.ProcessId)
            || string.IsNullOrWhiteSpace(ctx.BizPK))
            return [];

        try
        {
            var tracks = Client.ManagerFactory.Transitions
                .GetTransitionInstanceListByProcessInstance(ctx.BizPK!, ctx.ProcessId!, ctx.ProcessInstanceId!)
                ?? [];
            var ids = new List<string>();
            foreach (var t in tracks)
            {
                if (t == null || t.RecordStatusInvalid != 1 || TrackKinds.IsGraphTrack(t))
                    continue;
                if (!string.Equals(t.VerbId, "Run", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!string.IsNullOrWhiteSpace(t.FromActId))
                    ids.Add(t.FromActId);
            }

            return ids;
        }
        catch
        {
            return [];
        }
    }

    ScenarioActor? TryResolveNextAssignee(ScenarioStep step, RunContext ctx)
    {
        var key = TryGetArg(step, "nextAssignee")
                  ?? TryGetArg(step, "assignee")
                  ?? TryGetArg(step, "toActor");
        if (string.IsNullOrWhiteSpace(key))
            return null;
        return ResolveActor(ctx, key);
    }

    static List<ScenarioActor> ResolveToActors(ScenarioStep step, RunContext ctx)
    {
        var list = new List<ScenarioActor>();
        var single = TryGetArg(step, "toActor");
        if (!string.IsNullOrWhiteSpace(single))
            list.Add(ResolveActor(ctx, single));

        if (step.Args is not null
            && step.Args.TryGetValue("toActors", out var arr)
            && arr.ValueKind == System.Text.Json.JsonValueKind.Array)
        {
            foreach (var el in arr.EnumerateArray())
                list.Add(ResolveActorEntry(ctx, el));
        }

        return list;
    }

    static Performer ToPerformer(ScenarioActor a)
    {
        var p = new Performer(a.UserId, a.UserName ?? a.UserId);
        if (!string.IsNullOrWhiteSpace(a.GroupId))
            p.GroupId = a.GroupId;
        if (!string.IsNullOrWhiteSpace(a.GroupRole))
            p.GroupRole = a.GroupRole;
        if (a.Weight is > 0)
            p.Weight = a.Weight.Value;
        if (a.AssigneeRole is 0 or 1 or 2)
            p.AssigneeRole = a.AssigneeRole;
        return p;
    }

    void ApplyConditions(RunBuilder builder, ScenarioStep step, RunContext ctx)
    {
        foreach (var (name, value) in CollectConditions(step, ctx))
            builder.IfCondition(name, value);
    }

    void MergeConditions(FlowCommandContext command, ScenarioStep step, RunContext ctx)
    {
        command.Conditions ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in CollectConditions(step, ctx))
            command.Conditions[name] = value;

        // Vote / Custom 态度：写入约定键，供 SeatApprovalResolver 读取
        var attitude = TryGetArg(step, "opinionAttitude") ?? TryGetArg(step, "attitude");
        if (!string.IsNullOrWhiteSpace(attitude))
        {
            command.Conditions[TrackContextKeys.OpinionAttitude] = attitude!;
            command.Conditions[TrackContextKeys.Attitude] = attitude!;
        }
    }

    Dictionary<string, string> CollectConditions(ScenarioStep step, RunContext ctx)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (ctx.Package.Seed.Variables is not null)
        {
            foreach (var (k, v) in ctx.Package.Seed.Variables)
                map[k] = JsonToString(v);
        }

        if (step.Args is not null
            && step.Args.TryGetValue("conditions", out var cond)
            && cond.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            foreach (var p in cond.EnumerateObject())
                map[p.Name] = JsonToString(p.Value);
        }

        // 扁平快捷：days / amount 等直接写在 args 上
        if (step.Args is not null)
        {
            foreach (var (k, v) in step.Args)
            {
                if (k is "conditions" or "title" or "assignee" or "assignees" or "nextAssignee"
                    or "nextAssignees" or "toActor" or "toActors" or "mode" or "targetActivityId"
                    or "toActivity" or "adminOps" or "jumpOption" or "opinionAttitude" or "attitude"
                    or "messageTopic" or "topic" or "pageSize" or "pageIndex" or "signalTopic"
                    or "rejectMode" or "rejectReturnActivityId" or "returnActivityId"
                    or "cancelBrothers" or "isCancellingBrothersNode"
                    or "recreateMultipleInstance" or "recreatedMultipleInstanceWhenResending")
                    continue;
                map[k] = JsonToString(v);
            }
        }

        return map;
    }

    static string JsonToString(System.Text.Json.JsonElement el) =>
        el.ValueKind switch
        {
            System.Text.Json.JsonValueKind.String => el.GetString() ?? "",
            System.Text.Json.JsonValueKind.Number => el.ToString(),
            System.Text.Json.JsonValueKind.True => "true",
            System.Text.Json.JsonValueKind.False => "false",
            System.Text.Json.JsonValueKind.Null => "",
            _ => el.ToString()
        };

    List<LeftSeatInfo> ListLeftSeats(string processInstanceId, string? bizPk = null)
    {
        var result = new List<LeftSeatInfo>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var piId in ResolveRelatedProcessInstanceIds(processInstanceId, bizPk))
        {
            var activities = Wf.GetActivityInstanceList(piId) ?? Array.Empty<ActivityInstanceEntity>();
            foreach (var ai in activities)
            {
                if (ai is null || string.IsNullOrWhiteSpace(ai.ActivityInstanceId))
                    continue;
                var tasks = Client.ManagerFactory.Tasks.GetTaskListByActivity(piId, ai.ActivityInstanceId) ?? [];
                foreach (var t in tasks)
                {
                    if (t is null || string.IsNullOrWhiteSpace(t.TaskId) || !seen.Add(t.TaskId))
                        continue;
                    result.Add(new LeftSeatInfo
                    {
                        TaskId = t.TaskId,
                        UserId = t.SignId,
                        ActivityId = ai.ActivityId,
                        TaskState = t.TaskState is short ts ? ((TaskStateEnum)ts).ToString() : null,
                        ActivityState = ai.ActivityState is short ast ? ((ActivityStateEnum)ast).ToString() : null
                    });
                }
            }
        }

        return result;
    }

    List<OpenTaskInfo> ListOpenTasks(string processInstanceId, string? bizPk = null)
    {
        var result = new List<OpenTaskInfo>();
        foreach (var piId in ResolveRelatedProcessInstanceIds(processInstanceId, bizPk))
            AppendOpenTasks(result, piId);
        return result;
    }

    IEnumerable<string> ResolveRelatedProcessInstanceIds(string processInstanceId, string? bizPk)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { processInstanceId };
        if (string.IsNullOrWhiteSpace(bizPk))
            return set;

        try
        {
            var list = Wf.GetProcessInstanceListByBizPK(bizPk!) ?? [];
            foreach (var pi in list)
            {
                if (string.IsNullOrWhiteSpace(pi?.ProcessInstanceId))
                    continue;
                // 含子流程实例（同 BizPK）；办结后的历史实例仍可扫，无打开待办则空
                set.Add(pi.ProcessInstanceId!);
            }
        }
        catch
        {
            /* ignore */
        }

        return set;
    }

    void AppendOpenTasks(List<OpenTaskInfo> result, string processInstanceId)
    {
        // 按实例扫打开待办：Close 后活动可能已 Complete，Waiting 仍须计入
        var activities = Wf.GetActivityInstanceList(processInstanceId) ?? Array.Empty<ActivityInstanceEntity>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var ai in activities)
        {
            if (ai is null || string.IsNullOrWhiteSpace(ai.ActivityInstanceId))
                continue;
            if (ai.ActivityType is (short)ActivityTypeEnum.GatewayNode
                or (short)ActivityTypeEnum.StartNode
                or (short)ActivityTypeEnum.EndNode
                or (short)ActivityTypeEnum.IntermediateNode)
                continue;

            var tasks = Client.ManagerFactory.Tasks.GetTaskListByActivity(processInstanceId, ai.ActivityInstanceId)
                        ?? [];
            foreach (var t in tasks)
            {
                if (t.TaskState is not ((short)TaskStateEnum.Waiting or (short)TaskStateEnum.Reading))
                    continue;
                if (!string.IsNullOrWhiteSpace(t.TaskId) && !seen.Add(t.TaskId))
                    continue;
                result.Add(new OpenTaskInfo
                {
                    TaskId = t.TaskId,
                    UserId = t.SignId,
                    UserName = t.SignName,
                    ActivityId = ai.ActivityId,
                    TaskState = t.TaskState ?? 0,
                    ActivityType = ai.ActivityType ?? 0
                });
            }
        }
    }

    static OpenTaskInfo? PreferWorkItemTask(IReadOnlyList<OpenTaskInfo> candidates)
    {
        if (candidates.Count == 0)
            return null;
        return candidates.FirstOrDefault(t =>
                   t.ActivityType is (short)ActivityTypeEnum.TaskNode
                       or (short)ActivityTypeEnum.MultiSignNode)
               ?? candidates.FirstOrDefault(t =>
                   t.ActivityType is not (short)ActivityTypeEnum.SubProcessNode)
               ?? candidates[0];
    }

    static List<ScenarioActor> ResolveFirstHopAssignees(ScenarioStep step, RunContext ctx, ScenarioActor starter)
    {
        var list = ResolveToActors(step, ctx);
        if (list.Count > 0)
            return list;

        if (step.Args is not null
            && step.Args.TryGetValue("assignees", out var arr)
            && arr.ValueKind == System.Text.Json.JsonValueKind.Array)
        {
            foreach (var el in arr.EnumerateArray())
                list.Add(ResolveActorEntry(ctx, el));
            if (list.Count > 0)
                return list;
        }

        var keySingle = TryGetArg(step, "assignee")
                        ?? TryGetArg(step, "toActor");
        if (!string.IsNullOrWhiteSpace(keySingle))
            return [ResolveActor(ctx, keySingle)];
        if (ctx.ActorMap.TryGetValue("approver", out var approver))
            return [approver];
        return [starter];
    }

    static ScenarioActor ResolveActor(RunContext ctx, string? actorKey)
    {
        if (string.IsNullOrWhiteSpace(actorKey))
            throw new InvalidOperationException("step.actor required");
        if (!ctx.ActorMap.TryGetValue(actorKey, out var actor))
            throw new InvalidOperationException($"Unknown actor '{actorKey}'");
        return actor;
    }

    /// <summary>
    /// toActors 项：字符串 actor 键，或 <c>{ "actor": "assist", "assigneeRole": 1 }</c>。
    /// </summary>
    static ScenarioActor ResolveActorEntry(RunContext ctx, System.Text.Json.JsonElement el)
    {
        if (el.ValueKind == System.Text.Json.JsonValueKind.String)
            return ResolveActor(ctx, el.GetString());

        if (el.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            string? key = null;
            int? role = null;
            foreach (var p in el.EnumerateObject())
            {
                if (string.Equals(p.Name, "actor", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(p.Name, "toActor", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(p.Name, "key", StringComparison.OrdinalIgnoreCase))
                {
                    key = p.Value.ValueKind == System.Text.Json.JsonValueKind.String
                        ? p.Value.GetString()
                        : p.Value.ToString();
                }
                else if (string.Equals(p.Name, "assigneeRole", StringComparison.OrdinalIgnoreCase)
                         || string.Equals(p.Name, "role", StringComparison.OrdinalIgnoreCase))
                {
                    if (p.Value.ValueKind == System.Text.Json.JsonValueKind.Number
                        && p.Value.TryGetInt32(out var n))
                        role = n;
                    else if (p.Value.ValueKind == System.Text.Json.JsonValueKind.String
                             && int.TryParse(p.Value.GetString(), out var parsed))
                        role = parsed;
                }
            }

            var actor = ResolveActor(ctx, key);
            if (role is null)
                return actor;
            return new ScenarioActor
            {
                UserId = actor.UserId,
                UserName = actor.UserName,
                DeptId = actor.DeptId,
                Roles = actor.Roles,
                GroupId = actor.GroupId,
                GroupRole = actor.GroupRole,
                Weight = actor.Weight,
                AssigneeRole = role
            };
        }

        var fallback = el.ToString();
        if (!string.IsNullOrWhiteSpace(fallback))
            return ResolveActor(ctx, fallback);
        throw new InvalidOperationException("toActors item must be actor key or { actor, assigneeRole }.");
    }

    static void EnsureSuccess(WfExecutedResult exec, string verb)
    {
        if (exec.Status == WfExecutedStatus.Success)
            return;
        var reason = string.IsNullOrWhiteSpace(exec.ReasonCode) ? exec.ValidationCode : exec.ReasonCode;
        throw new ScenarioStepFailedException(
            verb,
            exec.ExceptionType,
            reason,
            $"{verb} failed: status={exec.Status} reason={reason} message={exec.Message} exceptionType={exec.ExceptionType} validation={exec.ValidationCode}");
    }

    void DrainHookOutbox()
    {
        try
        {
            var worker = new HookOutboxWorker(Client);
            for (var i = 0; i < 20; i++)
            {
                if (worker.ProcessPending(null!, 50) <= 0)
                    break;
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("hook outbox drain failed: " + ex.Message, ex);
        }
    }

    protected static string? TryGetArg(ScenarioStep step, string name)
    {
        if (step.Args is null || !step.Args.TryGetValue(name, out var el))
            return null;
        return el.ValueKind == System.Text.Json.JsonValueKind.String ? el.GetString() : el.ToString();
    }

    static void ApplyFissionStart(FlowCommandContext command, ScenarioStep step)
    {
        if (IsTruthyArg(step, "fissionRequired"))
            command.FissionRequired = true;
        if (int.TryParse(TryGetArg(step, "fissionMaxGeneration"), out var limit))
            command.FissionMaxGeneration = limit;
        command.FissionJoinPolicy = TryGetArg(step, "fissionJoinPolicy");
        command.FissionThreshold = TryGetArg(step, "fissionThreshold");
        command.FissionLateItemArrival = TryGetArg(step, "fissionLateItemArrival");
        command.FissionThresholdRemainder = TryGetArg(step, "fissionThresholdRemainder");
        command.FissionReturnFuse = TryGetArg(step, "fissionReturnFuse");
        if (step.Args != null && step.Args.TryGetValue("fissionFuseSameActivity", out var fuseEl)
            && (fuseEl.ValueKind == System.Text.Json.JsonValueKind.False
                || string.Equals(fuseEl.ToString(), "false", StringComparison.OrdinalIgnoreCase)))
            command.FissionFuseSameActivity = false;
        if (step.Args is null || !step.Args.TryGetValue("fissionItems", out var el)
            || el.ValueKind != System.Text.Json.JsonValueKind.Array)
            return;
        var list = new List<FissionItemInput>();
        foreach (var row in el.EnumerateArray())
        {
            if (row.ValueKind != System.Text.Json.JsonValueKind.Object)
                continue;
            list.Add(new FissionItemInput
            {
                ItemBizPK = ReadJsonString(row, "itemBizPK") ?? ReadJsonString(row, "ItemBizPK"),
                ItemBizCode = ReadJsonString(row, "itemBizCode") ?? ReadJsonString(row, "ItemBizCode"),
                Title = ReadJsonString(row, "title") ?? ReadJsonString(row, "Title")
            });
        }
        command.FissionItems = list;
    }

    static void ApplyItemDecisions(FlowCommandContext command, ScenarioStep step)
    {
        command.CohortId = TryGetArg(step, "cohortId");
        if (step.Args is null || !step.Args.TryGetValue("itemDecisions", out var el)
            || el.ValueKind != System.Text.Json.JsonValueKind.Array)
            return;
        var list = new List<FissionItemDecision>();
        foreach (var row in el.EnumerateArray())
        {
            if (row.ValueKind != System.Text.Json.JsonValueKind.Object)
                continue;
            list.Add(new FissionItemDecision
            {
                ItemId = ReadJsonString(row, "itemId") ?? ReadJsonString(row, "ItemId"),
                ItemBizPK = ReadJsonString(row, "itemBizPK") ?? ReadJsonString(row, "ItemBizPK"),
                Verb = ReadJsonString(row, "verb") ?? ReadJsonString(row, "Verb"),
                SendBackTargetActivityId = ReadJsonString(row, "sendBackTargetActivityId")
                    ?? ReadJsonString(row, "SendBackTargetActivityId"),
                Opinion = ReadJsonString(row, "opinion") ?? ReadJsonString(row, "Opinion")
            });
        }
        command.ItemDecisions = list;
    }

    // 独立读取最终落库状态，避免 logContains 误匹配已过去的中间状态。
    IEnumerable<string> FissionAuditSnapshot(string id, string? processId)
    {
        using var kit = Client.UseRunSQL();
        var table = sailflow.run.FissionRuntime.ResolveBatchTable(Client, kit, processId, id);
        var rows = Client.Storages.GetRequired<sailflow.storage.IFissionItemStorage>()
            .ListByProcessInstance(kit, id, table);
        var groups = Client.Storages.GetRequired<sailflow.storage.IFissionCohortStorage>()
            .ListByProcessInstance(kit, id);
        var history = Client.Storages.GetRequired<sailflow.storage.IFissionDecisionStorage>()
            .ListByProcessInstance(kit, id, sailflow.run.FissionRuntime.ResolveDecisionTable(Client, kit, processId, id));
        yield return $"final:rows={rows.Count}:liveGroups={groups.Count(g => g.State == "Live")}:decisions={history.Count}:";
        foreach (var row in rows.OrderBy(i => i.ItemBizPK, StringComparer.OrdinalIgnoreCase))
            yield return $"final:{row.ItemBizPK}={row.State}:frozen={row.Frozen ?? 0}:";
    }

    void DumpFission(RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            return;
        if (!Client.Storages.TryGet<sailflow.storage.IFissionItemStorage>(out var store) || store == null)
            return;
        try
        {
            using var kit = Client.UseRunSQL();
            var pi = Wf.GetProcessInstance(ctx.ProcessInstanceId!);
            var table = sailflow.run.FissionRuntime.ResolveBatchTable(Client, kit, pi?.ProcessId, ctx.ProcessInstanceId!);
            if (Client.HotShard?.IsSharded(pi?.ProcessId) == true)
                ctx.LogLines.Add("shard:" + table);
            var dumpSeq = ctx.LogLines.Count(x => x.StartsWith("fissionProgress:", StringComparison.OrdinalIgnoreCase)) + 1;
            foreach (var item in store.ListByProcessInstance(kit, ctx.ProcessInstanceId!, table)
                         .OrderBy(x => x.ItemBizPK, StringComparer.OrdinalIgnoreCase))
            {
                ctx.LogLines.Add($"fission:{item.ItemBizPK}={item.State}:frozen={item.Frozen ?? 0}:dump={dumpSeq}");
            }
            if (Client.Storages.TryGet<sailflow.storage.IFissionDecisionStorage>(out var history))
            {
                var keys = store.ListByProcessInstance(kit, ctx.ProcessInstanceId!, table)
                    .ToDictionary(x => x.FissionItemId, x => x.ItemBizPK, StringComparer.OrdinalIgnoreCase);
                foreach (var decision in history.ListByProcessInstance(kit, ctx.ProcessInstanceId!, Client.HotShard?.ResolveFissionDecisionTable(pi?.ProcessId)))
                {
                    ctx.LogLines.Add($"decision:{keys[decision.FissionItemId]}={decision.Verb}");
                    if (!string.IsNullOrEmpty(decision.TargetCohortId) && !string.Equals(decision.TargetCohortId, decision.FissionCohortId, StringComparison.OrdinalIgnoreCase))
                        ctx.LogLines.Add($"reassigned:{keys[decision.FissionItemId]}={decision.Verb}");
                }
            }
            var progress = sailflow.run.FissionRuntime.QueryPack(Client, kit, ctx.ProcessInstanceId!);
            if (!string.IsNullOrEmpty(progress.FinishOutcome))
                ctx.LogLines.Add($"finish:{progress.FinishOutcome}");
            ctx.LogLines.Add(
                $"fissionProgress:live={progress.LiveCount}:arrived={progress.ArrivedCount}:released={progress.ReleasedCount}:returned={progress.ReturnedCount}:rejected={progress.RejectedCount}:cohorts={progress.LiveCohortCount}:gen={progress.MaxGeneration}:policy={progress.JoinPolicy}:dump={dumpSeq}");
        }
        catch (Exception error)
        {
            if (ctx.Package.Tags.Contains("fission")) throw;
            ctx.LogLines.Add("fission unavailable: " + error.Message);
        }
    }

    static string? ReadJsonString(System.Text.Json.JsonElement row, string name)
    {
        foreach (var p in row.EnumerateObject())
        {
            if (!string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                continue;
            return p.Value.ValueKind == System.Text.Json.JsonValueKind.String
                ? p.Value.GetString()
                : p.Value.ToString();
        }
        return null;
    }

    static (string ProcessId, string ProcessName, string ProcessCode, string Version, string BpmnProcessId) ReadProcessMeta(string xml)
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
        return (processId, name, code, version, bpmnId);
    }

    static string ResolveSeedBizChannel(RunContext ctx)
    {
        var raw = ctx.Package.Seed.BizChannel;
        return string.IsNullOrWhiteSpace(raw) ? "scenario" : raw.Trim();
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
