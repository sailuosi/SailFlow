using System.Xml;
using Microsoft.Extensions.Options;
using mooSQL.data;
using sailflow.biz.query;
using sailflow.data;
using sailflow.demo.oa.Crm;
using sailflow.demo.oa.Erp;
using sailflow.demo.oa.Hosting;
using sailflow.demo.oa.TimeOff;
using sailflow.hosting;
using sailflow.result;
using sailflow.service;
using sailflow.utils;

namespace sailflow.demo.oa.WfShell;

public static class WfEndpoints
{
    public static IEndpointRouteBuilder MapWfEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/oa/wf");

        api.MapPost("/bootstrap", (IHostEnvironment env, IWorkflowService wf, IOptions<DemoHostOptions> opts) =>
        {
            FixtureBootstrap.ImportAll(env, wf, opts.Value);
            return Results.Ok(new
            {
                ok = true,
                timeOff = opts.Value.TimeOffProcessId,
                crmDeal = opts.Value.CrmDealProcessId,
                crmReceipt = opts.Value.CrmReceiptProcessId,
                erpBill = opts.Value.ErpBillProcessId
            });
        });
        api.MapPost("/bootstrap/timeoff", (IHostEnvironment env, IWorkflowService wf, IOptions<DemoHostOptions> opts) =>
        {
            var ok = FixtureBootstrap.ImportOne(env, wf, "timeoff.bpmn", opts.Value.TimeOffProcessId, "请假审批", "TIMEOFF");
            return ok
                ? Results.Ok(new { ok = true, processId = opts.Value.TimeOffProcessId })
                : Results.NotFound(new { ok = false, message = "fixtures/timeoff.bpmn not found" });
        });

        api.MapGet("/definitions", (IOptions<DemoHostOptions> opts) =>
        {
            var o = opts.Value;
            return Results.Ok(new
            {
                ok = true,
                items = new object[]
                {
                    new { key = "timeoff", title = "请假审批", processId = o.TimeOffProcessId, processCode = "TIMEOFF" },
                    new { key = "crm-deal", title = "合同审批", processId = o.CrmDealProcessId, processCode = "CRM_DEAL" },
                    new { key = "crm-receipt", title = "回款审批", processId = o.CrmReceiptProcessId, processCode = "CRM_RECEIPT" },
                    new { key = "erp-bill", title = "ERP单据审批", processId = o.ErpBillProcessId, processCode = "ERP_BILL" }
                }
            });
        });

        api.MapGet("/process/new-xml", () =>
        {
            var guid = Guid.NewGuid();
            var processId = guid.ToString("D");
            var bpmnId = "Process_" + guid.ToString("N");
            var code = "OA_" + guid.ToString("N")[..8].ToUpperInvariant();
            var name = "OA " + guid.ToString("N")[..8];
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
            ProcessFileEntity? entity = null;
            try
            {
                entity = wf.GetProcessFile(body.ProcessId.Trim(), version);
            }
            catch
            {
                /* missing */
            }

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
                Status = (byte)(body.Status ?? 1),
                XmlContent = body.XmlContent
            };
            wf.SaveProcessFile(entity);
            wf.UpdateProcessUsingState(entity.ProcessId, entity.Version, 1);
            return Results.Ok(new { ok = true, processId = entity.ProcessId, version = entity.Version });
        });

        api.MapGet("/launchers", () => Results.Ok(new
        {
            ok = true,
            items = new object[]
            {
                new { key = "timeoff", title = "请假申请", path = "/oa/timeoff/create", mode = "create-start" },
                new { key = "crm-deal", title = "合同（草稿再提交）", path = "/crm/deal", mode = "draft-submit" },
                new { key = "crm-receipt", title = "回款（草稿再提交）", path = "/crm/receipt", mode = "draft-submit" },
                new { key = "erp-po", title = "采购订单", path = "/erp/po", mode = "draft-submit" },
                new { key = "erp-so", title = "销售订单", path = "/erp/so", mode = "draft-submit" },
                new { key = "erp-pay", title = "付款单", path = "/erp/pay", mode = "draft-submit" },
                new { key = "erp-collect", title = "收款单", path = "/erp/collect", mode = "draft-submit" },
                new { key = "erp-more", title = "更多 ERP 单据", path = "/erp", mode = "hub" }
            }
        }));

        api.MapGet("/instances", (
            string? userId,
            int? pageIndex,
            int? pageSize,
            HttpRequest request,
            WorkflowQueryService query,
            IOptions<DemoHostOptions> opts) =>
        {
            var user = ResolveUser(request, userId, null, opts.Value);
            var (items, total) = query.QueryProcessInstancesPaged(new ProcessInstanceQuery
            {
                CreatedUserId = user.UserId,
                PageIndex = pageIndex is > 0 ? pageIndex.Value : 1,
                PageSize = pageSize is > 0 ? pageSize.Value : 20
            });
            return Results.Ok(new
            {
                ok = true,
                total,
                items = items.Select(pi => new
                {
                    pi.ProcessInstanceId,
                    pi.ProcessId,
                    pi.Version,
                    pi.ProcessName,
                    pi.Title,
                    pi.BizChannel,
                    pi.BizPK,
                    pi.ProcessState,
                    pi.CreatedUserId,
                    pi.CreatedUserName,
                    pi.CreatedDateTime
                })
            });
        });

        api.MapGet("/copyto", (
            string? userId,
            int? pageIndex,
            int? pageSize,
            HttpRequest request,
            SailCopytoService copyto,
            IOptions<DemoHostOptions> opts) =>
        {
            var user = ResolveUser(request, userId, null, opts.Value);
            var (items, total) = copyto.QueryMyPage(
                user.UserId,
                pageIndex is > 0 ? pageIndex.Value : 1,
                pageSize is > 0 ? pageSize.Value : 20);
            return Results.Ok(new
            {
                ok = true,
                total,
                items = items.Select(c => new
                {
                    c.ProcessCopytoId,
                    c.ProcessInstanceId,
                    c.ProcessId,
                    c.ProcessName,
                    c.BizPK,
                    c.TaskId,
                    c.TaskName,
                    c.CreatorId,
                    c.CreatorName,
                    c.Reason,
                    c.CreateTime
                })
            });
        });

        api.MapPost("/copyto", (
            CopytoCreateRequest body,
            HttpRequest request,
            SailCopytoService copyto,
            IWorkflowService wf,
            IOptions<DemoHostOptions> opts) =>
        {
            if (string.IsNullOrWhiteSpace(body.TaskId))
                return Results.BadRequest(new { ok = false, message = "TaskId required" });
            if (body.Targets == null || body.Targets.Count == 0)
                return Results.BadRequest(new { ok = false, message = "Targets required" });

            var creator = ResolveUser(request, body.UserId, body.UserName, opts.Value);
            var task = wf.GetTaskView(body.TaskId.Trim());
            if (task == null)
                return Results.NotFound(new { ok = false, message = "task not found" });

            var pi = string.IsNullOrWhiteSpace(task.ProcessInstanceId)
                ? null
                : wf.GetProcessInstance(task.ProcessInstanceId);

            var rows = new List<SailProcessCopytoEntity>();
            foreach (var t in body.Targets)
            {
                if (string.IsNullOrWhiteSpace(t.UserId)) continue;
                rows.Add(new SailProcessCopytoEntity
                {
                    UserId = t.UserId.Trim(),
                    UserName = string.IsNullOrWhiteSpace(t.UserName) ? t.UserId.Trim() : t.UserName!.Trim(),
                    StartUserId = pi?.CreatedUserId ?? "",
                    ProcessInstanceId = task.ProcessInstanceId ?? "",
                    ProcessId = task.ProcessId ?? "",
                    ProcessName = task.ProcessName ?? "",
                    BizPK = task.BizPK ?? "",
                    TaskId = task.TaskId ?? "",
                    TaskName = task.ActivityName ?? "",
                    CreatorId = creator.UserId,
                    CreatorName = creator.UserName,
                    Reason = body.Reason ?? ""
                });
            }

            if (rows.Count == 0)
                return Results.BadRequest(new { ok = false, message = "no valid targets" });

            var n = copyto.CreateMany(rows);
            return Results.Ok(new { ok = true, count = n });
        });

        api.MapGet("/tasks", (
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

        api.MapGet("/tasks/done", (
            string? userId,
            int? pageIndex,
            int? pageSize,
            HttpRequest request,
            SailClient client,
            IOptions<DemoHostOptions> opts) =>
        {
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

        api.MapGet("/task/{taskId}", (
            string taskId,
            IWorkflowService wf,
            DemoTimeOffService timeOff,
            DemoCrmDealService deals,
            DemoCrmReceiptService receipts,
            DemoErpBillService erpBills) =>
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
            object? biz = null;
            if (!string.IsNullOrWhiteSpace(task.BizPK))
            {
                if (string.Equals(task.BizChannel, DemoTimeOffStatus.FormCode, StringComparison.OrdinalIgnoreCase))
                    biz = timeOff.Get(task.BizPK);
                else if (string.Equals(task.BizChannel, DemoCrmDealCodes.FormCode, StringComparison.OrdinalIgnoreCase))
                    biz = deals.Get(task.BizPK);
                else if (string.Equals(task.BizChannel, DemoCrmReceiptCodes.FormCode, StringComparison.OrdinalIgnoreCase))
                    biz = receipts.Get(task.BizPK);
                else if (!string.IsNullOrWhiteSpace(task.BizChannel)
                         && DemoErpBillKinds.Catalog.Values.Any(v =>
                             string.Equals(v.FormCode, task.BizChannel, StringComparison.OrdinalIgnoreCase)))
                    biz = erpBills.Get(task.BizPK);
            }

            return Results.Ok(new
            {
                ok = true,
                canHandle,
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
                    pi.ProcessState
                },
                activityInstances = activities
                    .OrderBy(a => a.CreatedDateTime)
                    .Select(a => new
                    {
                        a.ActivityInstanceId,
                        a.ActivityName,
                        a.ActivityState,
                        a.CreatedDateTime,
                        a.EndedDateTime,
                        a.EndedUserName
                    }),
                biz
            });
        });

        api.MapPost("/run", (
            RunRequest body,
            HttpRequest request,
            SailClient client,
            IWorkflowService wf,
            IOptions<DemoHostOptions> opts) =>
            ExecuteVerb(body, request, client, wf, opts.Value, "Approve"));

        api.MapPost("/reject", (
            RunRequest body,
            HttpRequest request,
            SailClient client,
            IWorkflowService wf,
            IOptions<DemoHostOptions> opts) =>
            ExecuteVerb(body, request, client, wf, opts.Value, "Reject"));

        return app;
    }

    static IResult ExecuteVerb(
        RunRequest body,
        HttpRequest request,
        SailClient client,
        IWorkflowService wf,
        DemoHostOptions opts,
        string verb)
    {
        if (string.IsNullOrWhiteSpace(body.TaskId))
            return Results.BadRequest(new { ok = false, message = "TaskId required" });

        var user = ResolveUser(request, body.UserId, body.UserName, opts);
        var task = wf.GetTaskView(body.TaskId.Trim());
        if (task == null)
            return Results.NotFound(new { ok = false, message = "task not found" });

        var ctx = new FlowCommandContext
        {
            UserId = user.UserId,
            UserName = user.UserName,
            TaskId = body.TaskId.Trim(),
            ProcessId = task.ProcessId,
            Version = string.IsNullOrWhiteSpace(task.Version) ? "1" : task.Version,
            ProcessInstanceId = task.ProcessInstanceId,
            ActivityInstanceId = task.ActivityInstanceId,
            BizChannel = task.BizChannel,
            BizPK = task.BizPK
        };
        if (!string.IsNullOrWhiteSpace(body.Comment))
            ctx.Conditions["Comment"] = body.Comment.Trim();

        // 下一跳占位（结束节点）
        try
        {
            var next = wf.GetNextActivityTree(ctx, ctx.Conditions);
            var map = new Dictionary<string, PerformerList>(StringComparer.Ordinal);
            if (next != null)
            {
                foreach (var node in next)
                {
                    if (string.IsNullOrWhiteSpace(node?.ActivityId)) continue;
                    map[node.ActivityId!] = new PerformerList();
                }
            }

            if (map.Count == 0)
                map["EndEvent_1"] = new PerformerList();
            ctx.NextActivityPerformers = map;
        }
        catch
        {
            ctx.NextActivityPerformers = new Dictionary<string, PerformerList>
            {
                ["EndEvent_1"] = new PerformerList()
            };
        }

        var builder = client.CreateRunBuilder(ctx);
        var exec = string.Equals(verb, "Reject", StringComparison.OrdinalIgnoreCase)
            ? builder.Reject()
            : builder.Run();
        return Results.Ok(new
        {
            ok = exec.Status == WfExecutedStatus.Success,
            status = exec.Status.ToString(),
            message = exec.Message
        });
    }

    static string? ResolveFixturePath(IHostEnvironment env, string fileName)
    {
        var candidates = new[]
        {
            Path.Combine(env.ContentRootPath, "fixtures", fileName),
            Path.Combine(AppContext.BaseDirectory, "fixtures", fileName),
            Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "fixtures", fileName))
        };
        return candidates.FirstOrDefault(File.Exists);
    }

    static (string ProcessName, string ProcessCode, string Version) ReadProcessMeta(string xml)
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
            processCode = "TIMEOFF";
        var version = process.GetAttribute("version", "http://www.sailflow.com/schema/sf");
        if (string.IsNullOrWhiteSpace(version))
            version = "1";
        return (processName, processCode, version);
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
        t.SignId,
        t.SignName,
        t.TaskState,
        t.CreatedDateTime,
        t.CompletedAt
    };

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
        var hit = OaResourceService.SeedUsers
            .FirstOrDefault(u => string.Equals(u.UserId, id, StringComparison.OrdinalIgnoreCase));
        if (hit.UserId != null && string.IsNullOrWhiteSpace(userName) && string.IsNullOrWhiteSpace(headerName))
            name = hit.UserName;
        return (id, name);
    }

    public sealed class RunRequest
    {
        public string? TaskId { get; set; }
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? Comment { get; set; }
    }

    public sealed class CopytoCreateRequest
    {
        public string? TaskId { get; set; }
        public string? Reason { get; set; }
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public List<CopytoTarget>? Targets { get; set; }
    }

    public sealed class CopytoTarget
    {
        public string? UserId { get; set; }
        public string? UserName { get; set; }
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
        public int? Status { get; set; }
        public string? XmlContent { get; set; }
    }

    const string EmptyBpmnXml = """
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
}
