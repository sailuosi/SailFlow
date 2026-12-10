using System.Xml;
using Microsoft.Extensions.Options;
using sailflow.biz.query;
using sailflow.data;
using sailflow.demo.miniapi.Hosting;
using sailflow.hosting;
using sailflow.result;
using sailflow.samples.Schema;
using sailflow.service;
using sailflow.utils;

namespace sailflow.demo.miniapi.Endpoints;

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
            var result = SampleSchemaInitializer.InitDb(client, seed: true, includeAi: false, registerAiExecutor: false);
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

        api.MapPost("/process/import-fixture", (IHostEnvironment env, IWorkflowService wf) =>
        {
            var path = ResolveFixturePath(env);
            if (!File.Exists(path))
                return Results.NotFound(new { ok = false, message = $"fixture not found: {path}" });

            var xml = File.ReadAllText(path);
            var meta = ReadProcessMeta(xml);
            // p_process_id 为 Guid；BPMN process@id 可为 Process_{guidN}
            var processId = DemoLinearProcessId;
            var entity = new ProcessFileEntity
            {
                ProcessId = processId,
                ProcessName = meta.ProcessName,
                ProcessCode = meta.ProcessCode,
                Version = meta.Version,
                Status = 1,
                XmlContent = xml
            };
            wf.SaveProcessFile(entity);
            wf.UpdateProcessUsingState(entity.ProcessId, entity.Version, 1);
            return Results.Ok(new
            {
                ok = true,
                processId = entity.ProcessId,
                processName = entity.ProcessName,
                processCode = entity.ProcessCode,
                version = entity.Version,
                path
            });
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
            var rows = items.Select(t => new
            {
                t.TaskId,
                t.ProcessId,
                t.Version,
                t.ProcessInstanceId,
                t.ActivityId,
                t.ActivityName,
                t.SignId,
                t.SignName,
                t.TaskState,
                t.ActivityState,
                t.CreatedDateTime
            });
            return Results.Ok(new { ok = true, total, items = rows });
        });

        api.MapPost("/runtime/run", (
            RunDemoRequest body,
            HttpRequest request,
            SailClient client,
            IWorkflowService wf,
            IOptions<DemoHostOptions> opts) =>
        {
            if (string.IsNullOrWhiteSpace(body.TaskId))
                return Results.BadRequest(new { ok = false, message = "TaskId required" });

            var user = ResolveUser(request, body.UserId, body.UserName, opts.Value);
            var taskId = body.TaskId.Trim();
            var task = wf.GetTaskView(taskId);
            if (task == null)
                return Results.NotFound(new { ok = false, message = $"task not found: {taskId}" });

            // Run 要求 BizChannel + BizPK + ProcessId（见 CreateRuntimeInstanceAppRunning）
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
            // 引擎用 NextActivityPerformers.ContainsKey 匹配后续；结束节点也须占位键（可空列表）
            ctx.NextActivityPerformers = ResolveNextPerformerPlaceholders(wf, ctx);
            var exec = client.CreateRunBuilder(ctx).Run();
            return ToExecResult(exec);
        });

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

    static string ResolveFixturePath(IHostEnvironment env)
    {
        var candidates = new[]
        {
            Path.Combine(env.ContentRootPath, "fixtures", "demo-linear.bpmn"),
            Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "..", "..", "shared", "fixtures", "demo-linear.bpmn")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "fixtures", "demo-linear.bpmn"))
        };
        return candidates.FirstOrDefault(File.Exists) ?? candidates[0];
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
}
