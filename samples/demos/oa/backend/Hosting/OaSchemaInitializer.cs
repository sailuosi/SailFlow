using System.Globalization;
using mooSQL.data;
using mooSQL.data.model;
using sailflow.biz.query;
using sailflow.data;
using sailflow.hosting;
using sailflow.hub.Form;
using sailflow.hub.Logging;

using sailflow.demo.oa.Crm;
using sailflow.demo.oa.Erp;
using sailflow.demo.oa.TimeOff;

namespace sailflow.demo.oa.Hosting;

/// <summary>oa demo Schema：引擎表 + demo_timeoff（不引用 sailflow.external）。</summary>
public static class OaSchemaInitializer
{
    public sealed class InitDbResult
    {
        public string Progress { get; set; } = string.Empty;
        public int SeededRows { get; set; }
    }

    public static InitDbResult InitDb(SailClient client, bool seed = true)
    {
        ArgumentNullException.ThrowIfNull(client);
        var kit = client.UseRunSQL();
        var progress = EnsureCoreTables(kit);
        var seeded = seed ? EnsureMinimalSeed(kit) : 0;
        return new InitDbResult { Progress = progress, SeededRows = seeded };
    }

    public static ISailCollection UseOaSchema(this ISailCollection services, bool seed = true)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddFeature(new SailFeatureDescriptor
        {
            Name = "OaDemo.Schema",
            Phase = SailFeaturePhase.PostBuild,
            Order = 900,
            DependsOn = new[] { SailFeatureNames.Database },
            PostBuild = (c, _) => InitDb(c, seed)
        });
    }

    static string EnsureCoreTables(SQLBuilder kit)
    {
        var wk = kit.useDBInit()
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
            .createTable<FormEntity>()
            .createTable<FieldActivityEditEntity>()
            .createTable<SailProcessCopytoEntity>()
            .createTable<DemoTimeOffEntity>()
            .createTable<DemoCrmDealEntity>()
            .createTable<DemoCrmReceiptEntity>()
            .createTable<DemoCrmLeadEntity>()
            .createTable<DemoCrmAccountEntity>()
            .createTable<DemoCrmContactEntity>()
            .createTable<DemoCrmOppEntity>()
            .createTable<DemoErpVendorEntity>()
            .createTable<DemoErpCustomerEntity>()
            .createTable<DemoErpWarehouseEntity>()
            .createTable<DemoErpItemEntity>()
            .createTable<DemoErpAccountEntity>()
            .createTable<DemoErpBillEntity>();

        EnsureHotPathIndexes(kit);
        return wk.WorkingProgress?.ToString() ?? string.Empty;
    }

    static void EnsureHotPathIndexes(SQLBuilder kit)
    {
        TryCreateIndex(kit, "IX_sf_task_pi", "sf_task", "tk_proc_instance_id");
        TryCreateIndex(kit, "IX_sf_task_sign_state", "sf_task",
            "tk_sign_id", "tk_task_state", "tk_proc_instance_id");
        TryCreateIndex(kit, "IX_sf_task_state_created", "sf_task",
            "tk_task_state", "tk_crt_time");
        TryCreateIndex(kit, "IX_sf_task_state_due", "sf_task",
            "tk_task_state", "tk_due_at");
        TryCreateIndex(kit, "IX_sf_ai_pi_state", "sf_act_instance",
            "ai_proc_instance_id", "ai_activity_state");
        TryCreateIndex(kit, "IX_sf_pi_state_created", "sf_proc_instance",
            "pi_process_state", "pi_crt_time");
        TryCreateIndex(kit, "IX_sf_pi_creator_state", "sf_proc_instance",
            "pi_crt_user_id", "pi_process_state", "pi_crt_time");
        TryCreateIndex(kit, "IX_sf_pv_pi_name", "sf_proc_variable",
            "pv_proc_instance_id", "pv_name");
        TryCreateIndex(kit, "IX_sf_ti_pi", "sf_track",
            "ti_proc_instance_id");
        TryCreateIndex(kit, "IX_sf_ti_pi_group", "sf_track",
            "ti_proc_instance_id", "ti_group_key");
        TryCreateIndex(kit, "IX_sf_hook_outbox_status", "sf_hook_outbox",
            "ho_status", "ho_nxt_retry_at");
    }

    static void TryCreateIndex(SQLBuilder kit, string name, string table, params string[] columns)
    {
        try
        {
            var ddl = kit.useDDL();
            if (ddl.hasIndex(name))
                return;

            ddl.clear()
                .setTable(table)
                .setIndex(new List<string>(columns), name)
                .doCreateIndex();
        }
        catch
        {
            /* ignore */
        }
    }

    static int EnsureMinimalSeed(SQLBuilder kit)
    {
        if (kit.countBy<ProcessEntity>() > 0)
            return 0;

        var now = DateTime.UtcNow;
        var rows = new List<ProcessEntity>
        {
            new()
            {
                ProcessId = "a0e0e001-5eed-4000-8000-000000000001",
                ProcessName = "Sail Seed Hello",
                ProcessCode = "SEED_HELLO",
                Version = "1",
                Status = 1,
                AppType = "seed",
                XmlFileName = "seed-hello.xml",
                XmlContent = MinimalBpmnXml(),
                StartType = 0,
                EndType = 0,
                Description = "最小种子（可删）",
                CreatedDateTime = now
            }
        };

        var prev = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            return kit.insertList(rows);
        }
        finally
        {
            CultureInfo.CurrentCulture = prev;
            Thread.CurrentThread.CurrentCulture = prev;
        }
    }

    static string MinimalBpmnXml() =>
        "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
        "<bpmn:definitions xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" " +
        "xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" " +
        "xmlns:bpmndi=\"http://www.omg.org/spec/BPMN/20100524/DI\" " +
        "xmlns:dc=\"http://www.omg.org/spec/DD/20100524/DC\" " +
        "xmlns:di=\"http://www.omg.org/spec/DD/20100524/DI\" " +
        "xmlns:sf=\"http://www.sailflow.com/schema/sf\" " +
        "id=\"Definitions_SailSeed\" targetNamespace=\"http://bpmn.io/schema/bpmn\">" +
        "<bpmn:process id=\"Process_a0e0e0015eed40008000000000000001\" name=\"Sail Seed Hello\" isExecutable=\"true\" " +
        "sf:code=\"SEED_HELLO\" sf:version=\"1\">" +
        "<bpmn:startEvent id=\"StartEvent_1\" name=\"Start\">" +
        "<bpmn:outgoing>Flow_start_task</bpmn:outgoing>" +
        "</bpmn:startEvent>" +
        "<bpmn:userTask id=\"UserTask_1\" name=\"Hello Task\">" +
        "<bpmn:incoming>Flow_start_task</bpmn:incoming>" +
        "<bpmn:outgoing>Flow_task_end</bpmn:outgoing>" +
        "<bpmn:extensionElements>" +
        "<sf:assigneeResolve type=\"\" selectModel=\"Pick\" params=\"\" />" +
        "<sf:leaveJudge type=\"Collaborate\" params=\"{&quot;completeRate&quot;:1}\" />" +
        "</bpmn:extensionElements>" +
        "</bpmn:userTask>" +
        "<bpmn:endEvent id=\"EndEvent_1\" name=\"End\">" +
        "<bpmn:incoming>Flow_task_end</bpmn:incoming>" +
        "</bpmn:endEvent>" +
        "<bpmn:sequenceFlow id=\"Flow_start_task\" sourceRef=\"StartEvent_1\" targetRef=\"UserTask_1\" />" +
        "<bpmn:sequenceFlow id=\"Flow_task_end\" sourceRef=\"UserTask_1\" targetRef=\"EndEvent_1\" />" +
        "</bpmn:process>" +
        "<bpmndi:BPMNDiagram id=\"BPMNDiagram_1\">" +
        "<bpmndi:BPMNPlane id=\"BPMNPlane_1\" bpmnElement=\"Process_a0e0e0015eed40008000000000000001\">" +
        "<bpmndi:BPMNShape id=\"StartEvent_1_di\" bpmnElement=\"StartEvent_1\">" +
        "<dc:Bounds x=\"180\" y=\"160\" width=\"36\" height=\"36\" />" +
        "</bpmndi:BPMNShape>" +
        "<bpmndi:BPMNShape id=\"UserTask_1_di\" bpmnElement=\"UserTask_1\">" +
        "<dc:Bounds x=\"280\" y=\"138\" width=\"100\" height=\"80\" />" +
        "</bpmndi:BPMNShape>" +
        "<bpmndi:BPMNShape id=\"EndEvent_1_di\" bpmnElement=\"EndEvent_1\">" +
        "<dc:Bounds x=\"450\" y=\"160\" width=\"36\" height=\"36\" />" +
        "</bpmndi:BPMNShape>" +
        "<bpmndi:BPMNEdge id=\"Flow_start_task_di\" bpmnElement=\"Flow_start_task\">" +
        "<di:waypoint x=\"216\" y=\"178\" /><di:waypoint x=\"280\" y=\"178\" />" +
        "</bpmndi:BPMNEdge>" +
        "<bpmndi:BPMNEdge id=\"Flow_task_end_di\" bpmnElement=\"Flow_task_end\">" +
        "<di:waypoint x=\"380\" y=\"178\" /><di:waypoint x=\"450\" y=\"178\" />" +
        "</bpmndi:BPMNEdge>" +
        "</bpmndi:BPMNPlane>" +
        "</bpmndi:BPMNDiagram>" +
        "</bpmn:definitions>";
}
