using System;
using System.Collections.Generic;
using System.IO;
using mooSQL.data;
using sailflow.data;
using sailflow.factory;
using sailflow.hosting;
using sailflow.run;
using sailflow.utils;
using sailflow.xml;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>嵌套子流程：pi_sub_proc_id 保持 Guid，BPMN 子图 id 走 InvokedActivityId。</summary>
public sealed class NestedSubProcessGuidTests
{
    const string ParentProcessId = "a0e0e001-5eed-4000-8000-000000000025";
    const string ChildProcessId = "a0e0e001-5eed-4000-8000-000000000023";
    const string ChildProcessDefId = "c1d2e3f4-a5b6-4789-8abc-def012345601";

    [Fact]
    public void Nested_create_writes_parent_guid_and_bpmn_activity_id()
    {
        var parentAi = new ActivityInstanceEntity
        {
            ActivityInstanceId = "ai-sub-audit",
            ActivityId = "Sub_Audit",
            ProcessId = ParentProcessId
        };
        var nested = new SubProcessNode(new Activity { ActivityId = "Sub_Audit" })
        {
            SubProcessId = "Sub_Audit",
            SubProcessNested = new Process { ProcessId = "Sub_Audit", Name = "合规嵌套子流程" },
            ActivityInstance = parentAi
        };

        var entity = CreateManager().CreateNewProcessInstanceObject(
            new FlowCommandContext { BizPK = "biz-nested" },
            new ProcessEntity { ProcessId = "Sub_Audit", ProcessName = "合规嵌套子流程", Version = "1" },
            nested);

        Assert.True(Guid.TryParse(entity.SubProcessId, out var stored));
        Assert.Equal(Guid.Parse(ParentProcessId), stored);
        Assert.Equal(ParentProcessId, entity.ProcessId);
        Assert.Equal("Sub_Audit", entity.InvokedActivityId);
        Assert.Equal((short)SubProcessTypeEnum.Nested, entity.SubProcessType);
        Assert.NotEqual("Sub_Audit", entity.SubProcessId);
    }

    [Fact]
    public void Referenced_create_keeps_child_process_guid()
    {
        var parentAi = new ActivityInstanceEntity
        {
            ActivityInstanceId = "ai-sub-ref",
            ActivityId = "Sub_Ref",
            ProcessId = ParentProcessId
        };
        var referenced = new SubProcessNode(new Activity { ActivityId = "Sub_Ref" })
        {
            SubProcessId = ChildProcessId,
            SubProcessDefId = ChildProcessDefId,
            ActivityInstance = parentAi
        };

        var entity = CreateManager().CreateNewProcessInstanceObject(
            new FlowCommandContext { BizPK = "biz-ref" },
            new ProcessEntity { ProcessId = ChildProcessId, ProcessName = "引用子流程-子件", Version = "1" },
            referenced);

        Assert.True(Guid.TryParse(entity.SubProcessId, out var stored));
        Assert.Equal(Guid.Parse(ChildProcessId), stored);
        Assert.Equal("Sub_Ref", entity.InvokedActivityId);
        Assert.Equal((short)SubProcessTypeEnum.Referenced, entity.SubProcessType);
        Assert.Equal(ChildProcessDefId, entity.SubProcessDefId);
    }

    [Fact]
    public void Nested_model_loads_subgraph_by_invoked_activity_id()
    {
        var sail = CreateSailWithXml();
        var factory = new DefaultProcessModelFactory(sail);
        var instance = new ProcessInstanceEntity
        {
            ProcessId = ParentProcessId,
            Version = "1",
            SubProcessType = (short)SubProcessTypeEnum.Nested,
            SubProcessId = ParentProcessId,
            InvokedActivityId = "Sub_Audit"
        };

        var model = factory.CreateByProcessInstance(null, instance);
        Assert.NotNull(model);
        var audit = model.GetActivity("SubTask_Audit");
        Assert.NotNull(audit);
        Assert.Equal("SubTask_Audit", audit.ActivityId);
        Assert.Null(model.GetActivity("Task_Manager"));
    }

    [Fact]
    public void Nested_task_view_loads_subgraph_by_invoked_activity_id()
    {
        var sail = CreateSailWithXml();
        var factory = new DefaultProcessModelFactory(sail);
        var taskView = new TaskViewEntity
        {
            ProcessId = ParentProcessId,
            Version = "1",
            SubProcessType = (short)SubProcessTypeEnum.Nested,
            SubProcessId = ParentProcessId,
            InvokedActivityId = "Sub_Audit"
        };

        var model = factory.CreateByTask(null, taskView);
        Assert.NotNull(model);
        Assert.NotNull(model.GetActivity("SubTask_Audit"));
    }

    [Fact]
    public void Nested_model_requires_invoked_activity_id()
    {
        var sail = CreateSailWithXml();
        var factory = new DefaultProcessModelFactory(sail);
        var instance = new ProcessInstanceEntity
        {
            ProcessId = ParentProcessId,
            Version = "1",
            SubProcessType = (short)SubProcessTypeEnum.Nested,
            SubProcessId = ParentProcessId,
            InvokedActivityId = null
        };

        Assert.Null(factory.CreateByProcessInstance(null, instance));
    }

    [Fact]
    public void Referenced_model_still_loads_by_child_def_id()
    {
        var sail = CreateSailWithXml();
        var factory = new DefaultProcessModelFactory(sail);
        var instance = new ProcessInstanceEntity
        {
            ProcessId = ChildProcessId,
            Version = "1",
            SubProcessType = (short)SubProcessTypeEnum.Referenced,
            SubProcessId = ChildProcessId,
            SubProcessDefId = ChildProcessDefId,
            InvokedActivityId = "Sub_Ref"
        };

        var model = factory.CreateByProcessInstance(null, instance);
        Assert.NotNull(model);
        Assert.NotNull(model.GetActivity("Task_ChildReview"));
    }

    [Fact]
    public void Startup_fallback_does_not_query_nested_bpmn_id_as_guid()
    {
        var creator = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "engine", "src", "Core", "Runtime", "RuntimeInstanceCreator.cs"));
        Assert.Contains("GetSubProcessInstanceByInvokedActivity", creator);
        Assert.Contains("SubProcessNested != null", creator);

        var storage = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src", "core", "ext", "data", "src", "Storage", "DefaultProcessInstanceStorage.cs"));
        Assert.Contains("ListValidSubProcessByInvokedActivity", storage);
        Assert.Contains("pi.InvokedActivityId", storage);
    }

    static ProcessInstanceManager CreateManager()
    {
        var sail = new SailClient();
        sail.Dialect = new SailDialect(sail);
        sail.useClock(sailflow.runtime.UtcSailClock.Instance);
        sail.Config = new SailConfig(sail);
        return new ProcessInstanceManager(sail);
    }

    static SailClient CreateSailWithXml()
    {
        var parentXml = File.ReadAllText(Path.Combine(FindRepoRoot(), "samples", "shared", "fixtures", "logic", "complexroute.bpmn"));
        var childXml = File.ReadAllText(Path.Combine(FindRepoRoot(), "samples", "shared", "fixtures", "logic", "refsubchild.bpmn"));
        var processes = new StubProcessManager
        {
            ByVersion = () => new ProcessEntity
            {
                ProcessId = ParentProcessId,
                ProcessName = "综合复杂路由",
                Version = "1",
                XmlContent = parentXml
            },
            ById = id => id == ChildProcessDefId
                ? new ProcessEntity
                {
                    ProcessDefId = ChildProcessDefId,
                    ProcessId = ChildProcessId,
                    ProcessName = "引用子流程-子件",
                    Version = "1",
                    XmlContent = childXml
                }
                : null
        };
        var sail = new SailClient();
        sail.Config = new SailConfig(sail) { ExpiredDaysEnabled = false };
        sail.ManagerFactory = new StubManagerFactory(processes);
        return sail;
    }

    static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "core", "pure", "engine");
            if (Directory.Exists(candidate))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Cannot locate sailflow repo root from " + AppContext.BaseDirectory);
    }

    sealed class StubManagerFactory : IManagerFactory
    {
        public StubManagerFactory(IProcessManager processes) => Processes = processes;
        public IActivityInstanceManager Activities => throw new NotImplementedException();
        public ITaskManager Tasks => throw new NotImplementedException();
        public IProcessManager Processes { get; }
        public IProcessInstanceManager ProcessInstances => throw new NotImplementedException();
        public IProcessVariableManager ProcessVariables => throw new NotImplementedException();
        public IProcessVariableResolver ProcessVariableResolver => throw new NotImplementedException();
        public ITransitionInstanceManager Transitions => throw new NotImplementedException();
        public IVariableManager Variables => throw new NotImplementedException();
        public IHookOutboxManager HookOutbox => throw new NotImplementedException();
        public IRuleSetManager RuleSets => throw new NotImplementedException();
        public IRuleSetExecutionManager RuleSetExecutions => throw new NotImplementedException();
        public IJobInfoManager JobInfos => throw new NotImplementedException();
        public ILogManager Logs => throw new NotImplementedException();
        public IPreviousStepChecker PreviousSteps => throw new NotImplementedException();
        public INextStepParser NextSteps => throw new NotImplementedException();
        public ISignForwardStepMaker SignForwardSteps => throw new NotImplementedException();
    }

    sealed class StubProcessManager : IProcessManager
    {
        public Func<ProcessEntity> ByVersion { get; set; }
        public Func<string, ProcessEntity> ById { get; set; }

        public ProcessEntity GetById(string id) => ById(id);
        public ProcessEntity GetById(SQLBuilder kit, string id) => ById(id);
        public ProcessEntity GetByVersion(string processId, string version, bool throwException = true) => ByVersion();
        public ProcessEntity GetByVersion(SQLBuilder kit, string processId, string version, bool throwException = true) => ByVersion();
        public ProcessEntity GetVersionUsing(string processId, bool isNotThrownException = true) => throw new NotImplementedException();
        public ProcessEntity GetVersionUsing(SQLBuilder kit, string processId, bool isNotThrownException) => throw new NotImplementedException();
        public ProcessEntity GetByName(string processName, string version = null) => throw new NotImplementedException();
        public ProcessEntity GetByCode(string processCode, string version = null) => throw new NotImplementedException();
        public ProcessEntity GetByVersionInternal(SQLBuilder kit, string processId, string version) => throw new NotImplementedException();
        public ProcessEntity GetByMessage(string topic) => throw new NotImplementedException();
        public ProcessEntity GetSingleByAppType(string appType) => throw new NotImplementedException();
        public ProcessEntity GetSingleByAppType(SQLBuilder kit, string appType) => throw new NotImplementedException();
        public List<ProcessEntity> GetAll() => throw new NotImplementedException();
        public string Insert(ProcessEntity entity) => throw new NotImplementedException();
        public string Insert(SQLBuilder kit, ProcessEntity entity) => throw new NotImplementedException();
        public void Update(ProcessEntity entity) => throw new NotImplementedException();
        public void Update(SQLBuilder kit, ProcessEntity entity) => throw new NotImplementedException();
        public void UpdateUsingState(string processId, string version, byte usingState) => throw new NotImplementedException();
        public string Upgrade(string processId, string version, string newVersion) => throw new NotImplementedException();
        public void UpgradePoolProcess(SQLBuilder kit, string originProcessId, string newProcessId, string newVersion) => throw new NotImplementedException();
        public void Delete(string id) => throw new NotImplementedException();
        public void Delete(string processId, string version) => throw new NotImplementedException();
        public void Delete(SQLBuilder kit, string processId) => throw new NotImplementedException();
        public void DeleteProcess(string processId, string version) => throw new NotImplementedException();
        public string CreateProcess(ProcessEntity entity) => throw new NotImplementedException();
        public ProcessFileEntity CreateProcessByXML(string xmlContent) => throw new NotImplementedException();
        public void SaveProcessFile(ProcessFileEntity entity) => throw new NotImplementedException();
        public void SaveProcessFileSingle(ProcessFileEntity entity) => throw new NotImplementedException();
        public void SaveProcessFileWithPool(ProcessFileEntity entity, System.Xml.XmlDocument xmlDoc, System.Xml.XmlNode xmlNodeCollaboration) => throw new NotImplementedException();
        public void SetProcessTimerType(string processId, string version) => throw new NotImplementedException();
        public void ImportProcess(string xmlContent) => throw new NotImplementedException();
        public ProcessFileEntity GetProcessFile(string processId, string version, IXPDLStorage extStorage = null) => throw new NotImplementedException();
        public ProcessFileEntity GetProcessFile(SQLBuilder kit, string processId, string version, IXPDLStorage extStorage = null) => throw new NotImplementedException();
        public ProcessFileEntity GetProcessFileById(string id, IXPDLStorage extStorage = null) => throw new NotImplementedException();
        public System.Xml.XmlDocument GetProcessXmlDocument(string processId, string version, IXPDLStorage extStorage = null) => throw new NotImplementedException();
    }
}
