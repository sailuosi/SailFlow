using System.Xml;
using Microsoft.Extensions.Options;
using mooSQL.data;
using sailflow.biz.query;
using sailflow.data;
using sailflow.demo.miniapi.Hosting;
using sailflow.hosting;
using sailflow.result;
using sailflow.service;
using sailflow.utils;

namespace sailflow.demo.miniapi.Endpoints;

public sealed record IndependentPack(string PackId, List<string> ItemKeys);

public static class DemoEndpoints
{
    /// <summary>与 fixtures/demo-linear.bpmn 对应的逻辑 ProcessId（Guid）。</summary>
    public const string DemoLinearProcessId = "b1e0e001-5eed-4000-8000-0000000000d1";

    public const string EmptyBpmnXml = """
        <?xml version="1.0" encoding="UTF-8"?>
        <bpmn:definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
          xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL"
          xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI"
          xmlns:dc="http://www.omg.org/spec/DD/20100524/DC"
          xmlns:di="http://www.omg.org/spec/DD/20100524/DI"
          xmlns:sf="http://www.sailflow.com/schema/sf"
          id="Definitions_DemoEmpty"
          targetNamespace="http://bpmn.io/schema/bpmn">
          <bpmn:process id="Process_DemoEmpty" name="Demo Empty" isExecutable="true" sf:code="DEMO_EMPTY" sf:version="1">
            <bpmn:startEvent id="StartEvent_1" name="开始" />
          </bpmn:process>
          <bpmndi:BPMNDiagram id="BPMNDiagram_1">
            <bpmndi:BPMNPlane id="BPMNPlane_1" bpmnElement="Process_DemoEmpty">
              <bpmndi:BPMNShape id="StartEvent_1_di" bpmnElement="StartEvent_1">
                <dc:Bounds x="180" y="160" width="36" height="36" />
              </bpmndi:BPMNShape>
            </bpmndi:BPMNPlane>
          </bpmndi:BPMNDiagram>
        </bpmn:definitions>
        """;

    public static IEndpointRouteBuilder MapDemoEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/demo");

        api.MapPost("/schema/ensure", (SailClient client) =>
        {
            var result = DemoSchemaInitializer.InitDb(client, seed: true);
            return Results.Ok(new { ok = true, progress = result.Progress, seeded = result.SeededRows });
        });

        api.MapGet("/process/new-xml", () =>
        {
            var guid = Guid.NewGuid();
            var processId = guid.ToString("D");
            var bpmnId = "Process_" + guid.ToString("N");
            var code = "DEMO_" + guid.ToString("N")[..8].ToUpperInvariant();
            var name = "Demo " + guid.ToString("N")[..8];
            var xml = EmptyBpmnXml
                .Replace("Process_DemoEmpty", bpmnId, StringComparison.Ordinal)
                .Replace("DEMO_EMPTY", code, StringComparison.Ordinal)
                .Replace("Demo Empty", name, StringComparison.Ordinal);
            return Results.Ok(new
            {
                processId,
                processName = name,
                processCode = code,
                version = "1",
                xmlContent = xml
            });
        });

        api.MapPost("/process/file/query", (ProcessFileQueryDto body, IWorkflowService wf) =>
        {
            if (string.IsNullOrWhiteSpace(body.ProcessId))
                return Results.BadRequest(new { ok = false, message = "ProcessId required" });
            var version = string.IsNullOrWhiteSpace(body.Version) ? "1" : body.Version!;
            var entity = wf.GetProcessFile(body.ProcessId.Trim(), version);
            return Results.Ok(new { ok = true, entity });
        });

        api.MapPost("/process/file/save", (ProcessFileSaveDto body, IWorkflowService wf) =>
        {
            if (string.IsNullOrWhiteSpace(body.ProcessId) || string.IsNullOrWhiteSpace(body.ProcessName))
                return Results.BadRequest(new { ok = false, message = "ProcessId and ProcessName required" });
            if (string.IsNullOrWhiteSpace(body.XmlContent))
                return Results.BadRequest(new { ok = false, message = "XmlContent required" });

            var entity = new ProcessFileEntity
            {
                ProcessId = body.ProcessId.Trim(),
                ProcessName = body.ProcessName.Trim(),
                ProcessCode = string.IsNullOrWhiteSpace(body.ProcessCode) ? body.ProcessId.Trim() : body.ProcessCode.Trim(),
                Version = string.IsNullOrWhiteSpace(body.Version) ? "1" : body.Version!.Trim(),
                Status = body.Status ?? 1,
                XmlContent = body.XmlContent
            };
            wf.SaveProcessFile(entity);
            wf.UpdateProcessUsingState(entity.ProcessId, entity.Version, 1);
            return Results.Ok(new { ok = true, processId = entity.ProcessId, version = entity.Version });
        });

        api.MapGet("/fixtures", (IHostEnvironment env) =>
        {
            var root = DemoFixtures.ResolveFixturesRoot(env);
            var items = DemoFixtures.All.Select(x =>
            {
                var path = root == null ? null : Path.GetFullPath(Path.Combine(root, x.RelativePath));
                return new
                {
                    key = x.Key,
                    group = x.Group,
                    title = x.Title,
                    relativePath = x.RelativePath,
                    processId = x.ProcessId,
                    dependsOnKey = x.DependsOnKey,
                    available = path != null && File.Exists(path)
                };
            }).ToList();
            return Results.Ok(new { ok = true, root, items });
        });

        api.MapPost("/process/import-fixture", (
            IHostEnvironment env,
            IWorkflowService wf,
            string? key) =>
        {
            var fixture = DemoFixtures.Find(key) ?? DemoFixtures.Find("demo-linear");
            if (fixture == null)
                return Results.NotFound(new { ok = false, message = $"unknown fixture key: {key}" });

            // 引用子流程：先导入依赖件
            if (!string.IsNullOrWhiteSpace(fixture.DependsOnKey))
            {
                var dep = DemoFixtures.Find(fixture.DependsOnKey);
                if (dep != null)
                    ImportOne(env, wf, dep);
            }

            var imported = ImportOne(env, wf, fixture);
            if (imported == null)
            {
                var expected = DemoFixtures.ResolveFile(env, fixture) ?? fixture.RelativePath;
                return Results.NotFound(new { ok = false, message = $"fixture not found: {expected}" });
            }

            return Results.Ok(imported);
        });

        api.MapPost("/runtime/start", (
            StartDemoRequest? body,
            HttpRequest request,
            IWorkflowService wf,
            SailClient client,
            IOptions<DemoHostOptions> opts) =>
        {
            var user = ResolveUser(request, body?.UserId, body?.UserName, opts.Value);
            var processId = string.IsNullOrWhiteSpace(body?.ProcessId)
                ? DemoLinearProcessId
                : body!.ProcessId!.Trim();
            var version = string.IsNullOrWhiteSpace(body?.Version) ? "1" : body!.Version!.Trim();
            var assigneeId = string.IsNullOrWhiteSpace(body?.AssigneeUserId) ? user.UserId : body!.AssigneeUserId!.Trim();
            var assigneeName = string.IsNullOrWhiteSpace(body?.AssigneeUserName) ? user.UserName : body!.AssigneeUserName!.Trim();

            var performers = ResolveFirstHopPerformers(wf, processId, version, assigneeId, assigneeName);
            var run = client.CreateRunBuilder(user.UserId, user.UserName)
                .UseProcess(processId, version)
                .UseBiz(Guid.NewGuid().ToString("N"), "miniapi-demo", bizName: "miniapi");
            if (performers != null)
                run.NextStep(performers);

            var exec = run.Start();
            return ToExecResult(exec);
        });

        // 裂变专题选项 B：行级独立实例。宿主保存批次与各实例的映射，可单独重试失败行。
        api.MapPost("/runtime/independent-items", (IndependentPack body, HttpRequest request,
            IWorkflowService wf, SailClient client, IOptions<DemoHostOptions> opts) =>
        {
            if (string.IsNullOrWhiteSpace(body.PackId) || body.ItemKeys is not { Count: > 0 and <= 200 }
                || body.ItemKeys.Any(string.IsNullOrWhiteSpace)
                || body.ItemKeys.Select(k => k.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != body.ItemKeys.Count)
                return Results.BadRequest("请提供批次号及 1 至 200 个唯一行主键。");
            var user = ResolveUser(request, null, null, opts.Value);
            var results = new List<object>();
            foreach (var key in body.ItemKeys.Select(k => k.Trim()))
            {
                var builder = client.CreateRunBuilder(user.UserId, user.UserName)
                    .UseProcess(DemoLinearProcessId, "1")
                    .UseBiz(key, "miniapi-independent", bizName: body.PackId);
                var first = ResolveFirstHopPerformers(wf, DemoLinearProcessId, "1", user.UserId, user.UserName);
                if (first != null) builder.NextStep(first);
                var exec = builder.Start();
                results.Add(new { itemBizPK = key, exec.ProcessInstanceIdStarted, exec.Status, exec.Message });
            }
            return Results.Ok(new { body.PackId, items = results });
        });

        api.MapGet("/runtime/tasks", (
            string? userId,
            int? pageIndex,
            int? pageSize,
            HttpRequest request,
            WorkflowQueryService query,
            IOptions<DemoHostOptions> opts) =>
        {
            var user = ResolveUser(request, userId, null, opts.Value);
            var q = new TaskQuery
            {
                UserId = user.UserId,
                PageIndex = pageIndex is > 0 ? pageIndex.Value : 1,
                PageSize = pageSize is > 0 ? pageSize.Value : 20
            };
            var (items, total) = query.QueryReadyTasksPaged(q);
            return Results.Ok(new { ok = true, total, items = items.Select(ToTaskRow) });
        });

        api.MapGet("/runtime/tasks/done", (
            string? userId,
            int? pageIndex,
            int? pageSize,
            HttpRequest request,
            SailClient client,
            IOptions<DemoHostOptions> opts) =>
        {
            // 产品 QueryCompletedTasksPaged 仍要求 ProcessState=运行中，办结实例会被滤掉；
            // demo 已办放宽为「本人办结任务」，含已结束流程。
            var user = ResolveUser(request, userId, null, opts.Value);
            var size = pageSize is > 0 ? pageSize.Value : 20;
            var index = pageIndex is > 0 ? pageIndex.Value : 1;
            var clip = client.UseRunSQL().useClip();
            clip.from<TaskViewEntity>(out var t)
                .where(() => t.ActivityType == 4 || t.WorkItemType == 1)
                .where(() => t.TaskState, (short)TaskStateEnum.Completed)
                .where(() => t.EndedUserId, user.UserId)
                .orderByDesc(() => t.CompletedAt);
            var page = clip.select(t).setPage(size, index).queryPage();
            var items = page.Items?.ToList() ?? new List<TaskViewEntity>();
            return Results.Ok(new { ok = true, total = page.Total, items = items.Select(ToTaskRow) });
        });

        api.MapGet("/runtime/task/{taskId}", (
            string taskId,
            IWorkflowService wf) =>
        {
            if (string.IsNullOrWhiteSpace(taskId))
                return Results.BadRequest(new { ok = false, message = "TaskId required" });

            var task = wf.GetTaskView(taskId.Trim());
            if (task == null)
                return Results.NotFound(new { ok = false, message = $"task not found: {taskId}" });

            var pi = string.IsNullOrWhiteSpace(task.ProcessInstanceId)
                ? null
                : wf.GetProcessInstance(task.ProcessInstanceId);
            var activities = string.IsNullOrWhiteSpace(task.ProcessInstanceId)
                ? Array.Empty<ActivityInstanceEntity>()
                : wf.GetActivityInstanceList(task.ProcessInstanceId) ?? Array.Empty<ActivityInstanceEntity>();

            var canHandle = task.TaskState is (short)TaskStateEnum.Waiting or (short)TaskStateEnum.Reading;
            var processFile = !string.IsNullOrWhiteSpace(task.ProcessId)
                ? wf.GetProcessFile(task.ProcessId, string.IsNullOrWhiteSpace(task.Version) ? "1" : task.Version)
                : null;
            var buttonsSetting = DemoButtonsCatalog.ParseForActivity(processFile?.XmlContent, task.ActivityId);
            var nextNodes = ResolveNextNodes(wf, task);

            return Results.Ok(new
            {
                ok = true,
                canHandle,
                assigneeRole = task.AssigneeRole ?? 0,
                buttonsSetting,
                nextNodes,
                task = ToTaskRow(task),
                processInstance = pi == null ? null : new
                {
                    pi.ProcessInstanceId,
                    pi.ProcessId,
                    pi.Version,
                    pi.ProcessName,
                    pi.Title,
                    pi.BizChannel,
                    pi.BizPK,
                    pi.BizCode,
                    pi.BizName,
                    pi.ProcessState,
                    pi.CreatedUserId,
                    pi.CreatedUserName,
                    pi.CreatedDateTime,
                    pi.EndedDateTime
                },
                activityInstances = activities
                    .OrderBy(a => a.CreatedDateTime)
                    .Select(a => new
                    {
                        a.ActivityInstanceId,
                        a.ActivityId,
                        a.ActivityName,
                        a.ActivityType,
                        a.ActivityState,
                        a.WorkItemType,
                        a.SignIds,
                        a.SignNames,
                        a.CreatedDateTime,
                        a.EndedDateTime,
                        a.EndedUserId,
                        a.EndedUserName
                    }),
                form = new
                {
                    bound = false,
                    formId = (string?)null,
                    formName = (string?)null,
                    conf = (string?)null,
                    fieldsJson = (string?)null,
                    values = (object?)null,
                    hint = "当前 demo 未绑定动态表单；下方展示流程实例业务字段。"
                }
            });
        });

        api.MapPost("/runtime/command", (
            RunDemoRequest body,
            HttpRequest request,
            SailClient client,
            IWorkflowService wf,
            IOptions<DemoHostOptions> opts) =>
            ExecuteTaskVerb(body, request, client, wf, opts.Value, body.Verb ?? "Approve"));

        api.MapPost("/runtime/run", (
            RunDemoRequest body,
            HttpRequest request,
            SailClient client,
            IWorkflowService wf,
            IOptions<DemoHostOptions> opts) =>
            ExecuteTaskVerb(body, request, client, wf, opts.Value, "Approve"));

        api.MapPost("/runtime/reject", (
            RunDemoRequest body,
            HttpRequest request,
            SailClient client,
            IWorkflowService wf,
            IOptions<DemoHostOptions> opts) =>
            ExecuteTaskVerb(body, request, client, wf, opts.Value, "Reject"));

        api.MapGet("/users", () => Results.Ok(new
        {
            ok = true,
            items = new[]
            {
                new { userId = "demo-alice", userName = "Alice" },
                new { userId = "demo-bob", userName = "Bob" },
                new { userId = "demo-carol", userName = "Carol" }
            }
        }));

        return app;
    }

    static IResult ExecuteTaskVerb(
        RunDemoRequest body,
        HttpRequest request,
        SailClient client,
        IWorkflowService wf,
        DemoHostOptions opts,
        string verb)
    {
        if (string.IsNullOrWhiteSpace(body.TaskId))
            return Results.BadRequest(new { ok = false, message = "TaskId required" });

        var user = ResolveUser(request, body.UserId, body.UserName, opts);
        var taskId = body.TaskId.Trim();
        var task = wf.GetTaskView(taskId);
        if (task == null)
            return Results.NotFound(new { ok = false, message = $"task not found: {taskId}" });

        var ctx = new FlowCommandContext
        {
            UserId = user.UserId,
            UserName = user.UserName,
            TaskId = taskId,
            ProcessId = task.ProcessId,
            Version = string.IsNullOrWhiteSpace(task.Version) ? "1" : task.Version,
            ProcessInstanceId = task.ProcessInstanceId,
            ActivityInstanceId = task.ActivityInstanceId,
            BizChannel = string.IsNullOrWhiteSpace(task.BizChannel) ? "miniapi-demo" : task.BizChannel,
            BizPK = string.IsNullOrWhiteSpace(task.BizPK) ? task.ProcessInstanceId : task.BizPK
        };
        if (!string.IsNullOrWhiteSpace(body.Comment))
            ctx.Conditions["Comment"] = body.Comment.Trim();
        if (!string.IsNullOrWhiteSpace(body.Attitude))
            ctx.Conditions["Attitude"] = body.Attitude.Trim();

        ctx.Hurry = body.Hurry ?? 0;
        if (!string.IsNullOrWhiteSpace(body.Tips))
            ctx.Tips = body.Tips.Trim();
        if (body.RemindWays is { Count: > 0 })
            ctx.RowPara = "remindWay=" + string.Join(",", body.RemindWays.Where(x => !string.IsNullOrWhiteSpace(x)));

        var verbKey = (verb ?? "Approve").Trim();
        var activityKey = string.IsNullOrWhiteSpace(body.ActivityId) ? task.ActivityId : body.ActivityId!.Trim();
        if (body.Performers is { Count: > 0 } && !string.IsNullOrWhiteSpace(activityKey)
            && (NeedsPerformers(verbKey) || IsApproveLike(verbKey)))
        {
            var list = new PerformerList();
            foreach (var p in body.Performers)
            {
                if (string.IsNullOrWhiteSpace(p.UserId)) continue;
                list.Add(new Performer(p.UserId.Trim(), string.IsNullOrWhiteSpace(p.UserName) ? p.UserId.Trim() : p.UserName.Trim()));
            }
            ctx.NextActivityPerformers = new Dictionary<string, PerformerList>(StringComparer.Ordinal)
            {
                [activityKey] = list
            };
        }
        else if (IsApproveLike(verbKey) && !string.IsNullOrWhiteSpace(body.ActivityId))
        {
            // 结束/网关等：仅占位键
            ctx.NextActivityPerformers = new Dictionary<string, PerformerList>(StringComparer.Ordinal)
            {
                [activityKey] = new PerformerList()
            };
        }
        else
        {
            ctx.NextActivityPerformers = ResolveNextPerformerPlaceholders(wf, ctx);
        }

        if (string.Equals(verbKey, "SignForward", StringComparison.OrdinalIgnoreCase))
        {
            ctx.ControlParameterSheet ??= new ControlParameterSheet();
            ctx.ControlParameterSheet.SignForwardType = string.IsNullOrWhiteSpace(body.SignForwardType)
                ? "SignForwardParallel"
                : body.SignForwardType!.Trim();
        }

        var builder = client.CreateRunBuilder(ctx);
        var exec = verbKey.ToLowerInvariant() switch
        {
            "approve" or "run" or "votesubmit" => builder.Run(),
            "reject" => builder.Reject(),
            "sendback" => builder.SendBack(),
            "signforward" => builder.SignForward(),
            "transfer" => builder.Transfer(),
            "withdraw" => builder.Withdraw(),
            "resend" => builder.Resend(),
            "close" => builder.Close(),
            "jump" => builder.Jump(),
            "removeassignee" => builder.RemoveAssignee(),
            "changeassignee" => builder.ChangeAssignee(),
            "addassignee" => builder.AddAssignee(),
            _ => null
        };
        if (exec == null)
            return Results.BadRequest(new { ok = false, message = $"unsupported verb: {verbKey}" });
        return ToExecResult(exec);
    }

    static bool IsApproveLike(string verb) =>
        verb.Equals("Approve", StringComparison.OrdinalIgnoreCase)
        || verb.Equals("Run", StringComparison.OrdinalIgnoreCase)
        || verb.Equals("VoteSubmit", StringComparison.OrdinalIgnoreCase);

    static bool NeedsPerformers(string verb) =>
        verb.Equals("SignForward", StringComparison.OrdinalIgnoreCase)
        || verb.Equals("Transfer", StringComparison.OrdinalIgnoreCase)
        || verb.Equals("AddAssignee", StringComparison.OrdinalIgnoreCase)
        || verb.Equals("ChangeAssignee", StringComparison.OrdinalIgnoreCase)
        || verb.Equals("RemoveAssignee", StringComparison.OrdinalIgnoreCase)
        || verb.Equals("AddAssist", StringComparison.OrdinalIgnoreCase)
        || verb.Equals("AddInform", StringComparison.OrdinalIgnoreCase)
        || verb.Equals("Consult", StringComparison.OrdinalIgnoreCase)
        || verb.Equals("Delegate", StringComparison.OrdinalIgnoreCase);

    static object[] ResolveNextNodes(IWorkflowService wf, TaskViewEntity task)
    {
        try
        {
            var ctx = new FlowCommandContext
            {
                TaskId = task.TaskId,
                ProcessId = task.ProcessId,
                Version = string.IsNullOrWhiteSpace(task.Version) ? "1" : task.Version,
                ProcessInstanceId = task.ProcessInstanceId,
                ActivityInstanceId = task.ActivityInstanceId,
                UserId = task.SignId,
                UserName = task.SignName,
                BizChannel = task.BizChannel,
                BizPK = task.BizPK
            };
            var next = wf.GetNextActivityTree(ctx, ctx.Conditions);
            if (next == null) return Array.Empty<object>();
            return next
                .Where(n => !string.IsNullOrWhiteSpace(n?.ActivityId))
                .Select(n =>
                {
                    var t = (int)n.ActivityType;
                    var needs = t is 4 or 5 or 6; // Task / SubProcess / MultiSign
                    return (object)new
                    {
                        activityId = n.ActivityId,
                        activityName = string.IsNullOrWhiteSpace(n.ActivityName) ? n.ActivityId : n.ActivityName,
                        activityCode = n.ActivityCode,
                        activityType = t,
                        needsPerformer = needs
                    };
                })
                .ToArray();
        }
        catch
        {
            return Array.Empty<object>();
        }
    }

    static object ToTaskRow(TaskViewEntity t) => new
    {
        t.TaskId,
        t.ProcessId,
        t.Version,
        t.ProcessInstanceId,
        t.ActivityId,
        t.ActivityInstanceId,
        t.ActivityName,
        t.Title,
        t.ProcessName,
        t.BizChannel,
        t.BizPK,
        t.BizCode,
        t.SignId,
        t.SignName,
        t.AssigneeRole,
        t.Hurry,
        t.Tips,
        t.Msg,
        t.TaskState,
        t.ActivityState,
        t.ProcessState,
        t.ActiveAt,
        t.CompletedAt,
        t.CreatedDateTime,
        t.EndedUserId,
        t.EndedUserName
    };

    static IResult ToExecResult(WfExecutedResult exec)
    {
        var ok = exec.Status == WfExecutedStatus.Success;
        return Results.Ok(new
        {
            ok,
            status = exec.Status.ToString(),
            message = exec.Message,
            reasonCode = exec.ReasonCode,
            processInstanceId = exec.ProcessInstanceIdStarted
        });
    }

    static (string UserId, string UserName) ResolveUser(
        HttpRequest request,
        string? userId,
        string? userName,
        DemoHostOptions opts)
    {
        var headerUser = request.Headers["X-Demo-User"].FirstOrDefault();
        var headerName = request.Headers["X-Demo-User-Name"].FirstOrDefault();
        var id = !string.IsNullOrWhiteSpace(userId) ? userId!.Trim()
            : !string.IsNullOrWhiteSpace(headerUser) ? headerUser!.Trim()
            : opts.DefaultUserId;
        var name = !string.IsNullOrWhiteSpace(userName) ? userName!.Trim()
            : !string.IsNullOrWhiteSpace(headerName) ? headerName!.Trim()
            : opts.DefaultUserName;
        return (id, name);
    }

    static IDictionary<string, PerformerList> ResolveNextPerformerPlaceholders(
        IWorkflowService wf,
        FlowCommandContext context)
    {
        var map = new Dictionary<string, PerformerList>(StringComparer.Ordinal);
        try
        {
            var next = wf.GetNextActivityTree(context, context.Conditions);
            if (next != null)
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

    static IDictionary<string, PerformerList>? ResolveFirstHopPerformers(
        IWorkflowService wf,
        string processId,
        string version,
        string userId,
        string userName)
    {
        try
        {
            var tasks = wf.GetTaskActivityList(processId, version);
            var first = tasks?.FirstOrDefault(a => !string.IsNullOrWhiteSpace(a?.ActivityId));
            if (first == null)
            {
                var act = wf.GetFirstActivity(processId, version);
                if (act == null || string.IsNullOrWhiteSpace(act.ActivityId))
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

    static object? ImportOne(IHostEnvironment env, IWorkflowService wf, DemoFixtures.FixtureItem fixture)
    {
        var path = DemoFixtures.ResolveFile(env, fixture);
        if (path == null || !File.Exists(path))
            return null;

        var xml = File.ReadAllText(path);
        var meta = ReadProcessMeta(xml);
        var entity = new ProcessFileEntity
        {
            ProcessId = fixture.ProcessId,
            ProcessName = meta.ProcessName,
            ProcessCode = meta.ProcessCode,
            Version = meta.Version,
            Status = 1,
            XmlContent = xml
        };
        wf.SaveProcessFile(entity);
        wf.UpdateProcessUsingState(entity.ProcessId, entity.Version, 1);
        return new
        {
            ok = true,
            key = fixture.Key,
            group = fixture.Group,
            title = fixture.Title,
            processId = entity.ProcessId,
            processName = entity.ProcessName,
            processCode = entity.ProcessCode,
            version = entity.Version,
            path
        };
    }

    static (string ProcessId, string ProcessName, string ProcessCode, string Version) ReadProcessMeta(string xml)
    {
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        var nsmgr = new XmlNamespaceManager(doc.NameTable);
        nsmgr.AddNamespace("bpmn", "http://www.omg.org/spec/BPMN/20100524/MODEL");
        nsmgr.AddNamespace("sf", "http://www.sailflow.com/schema/sf");
        var process = doc.SelectSingleNode("//bpmn:process", nsmgr) as XmlElement
                      ?? throw new InvalidOperationException("fixture missing bpmn:process");
        var processId = process.GetAttribute("id");
        var processName = string.IsNullOrWhiteSpace(process.GetAttribute("name")) ? processId : process.GetAttribute("name");
        var processCode = process.GetAttribute("code", "http://www.sailflow.com/schema/sf");
        if (string.IsNullOrWhiteSpace(processCode))
            processCode = processId;
        var version = process.GetAttribute("version", "http://www.sailflow.com/schema/sf");
        if (string.IsNullOrWhiteSpace(version))
            version = "1";
        return (processId, processName, processCode, version);
    }
}

public sealed class ProcessFileQueryDto
{
    public string? ProcessId { get; set; }
    public string? Version { get; set; }
}

public sealed class ProcessFileSaveDto
{
    public string? ProcessId { get; set; }
    public string? ProcessName { get; set; }
    public string? ProcessCode { get; set; }
    public string? Version { get; set; }
    public byte? Status { get; set; }
    public string? XmlContent { get; set; }
}

public sealed class StartDemoRequest
{
    public string? ProcessId { get; set; }
    public string? Version { get; set; }
    public string? UserId { get; set; }
    public string? UserName { get; set; }
    public string? AssigneeUserId { get; set; }
    public string? AssigneeUserName { get; set; }
}

public sealed class RunDemoRequest
{
    public string? TaskId { get; set; }
    public string? UserId { get; set; }
    public string? UserName { get; set; }
    public string? Comment { get; set; }
    public string? Verb { get; set; }
    public string? ActivityId { get; set; }
    public string? SignForwardType { get; set; }
    public List<DemoPerformerDto>? Performers { get; set; }
    public int? Hurry { get; set; }
    public string? Tips { get; set; }
    public List<string>? RemindWays { get; set; }
    public string? Attitude { get; set; }
}

public sealed class DemoPerformerDto
{
    public string? UserId { get; set; }
    public string? UserName { get; set; }
}
