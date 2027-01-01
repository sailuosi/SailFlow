using mooSQL.config;
using mooSQL.data;
using mooSQL.data.model;
using sailflow.biz.Approval;
using sailflow.data;
using sailflow.events;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>审批门面终态回写只认主实例；子流程 Completed 不调 Handler。</summary>
public sealed class SailApprovalLifecycleSubProcessTests
{
    [Fact]
    public void SubProcess_completed_does_not_call_OnFinish()
    {
        using var env = ApprovalSqliteEnv.Create();
        var handler = new RecordingBusiness();
        var hook = new SailApprovalBusinessLifecycleHook(new[] { handler });
        var childId = env.InsertInstance(isSubProcess: true, ProcessStateEnum.Completed);

        hook.Handle(new FlowHookContext
        {
            Kit = env.Kit,
            BizChannel = handler.BizChannel,
            BizPK = "pk-sub",
            ProcessInstanceId = childId,
            EventType = EventFireTypeEnum.OnProcessCompleted
        });

        Assert.False(handler.FinishCalled);
    }

    [Fact]
    public void Main_completed_still_calls_OnFinish()
    {
        using var env = ApprovalSqliteEnv.Create();
        var handler = new RecordingBusiness();
        var hook = new SailApprovalBusinessLifecycleHook(new[] { handler });
        var mainId = env.InsertInstance(isSubProcess: false, ProcessStateEnum.Completed);

        hook.Handle(new FlowHookContext
        {
            Kit = env.Kit,
            BizChannel = handler.BizChannel,
            BizPK = "pk-main",
            ProcessInstanceId = mainId,
            EventType = EventFireTypeEnum.OnProcessCompleted
        });

        Assert.True(handler.FinishCalled);
    }

    sealed class RecordingBusiness : SailApprovalBusinessBase
    {
        public override string BizChannel => "scenario";
        public bool FinishCalled { get; private set; }

        public override void OnFinish(SailApprovalBusinessContext ctx) => FinishCalled = true;
    }

    sealed class ApprovalSqliteEnv : IDisposable
    {
        public required SailClient Client { get; init; }
        public required string DbPath { get; init; }

        public SQLBuilder Kit => Client.UseRunSQL();

        public static ApprovalSqliteEnv Create()
        {
            var path = Path.Combine(Path.GetTempPath(), "sailflow-approval-" + Guid.NewGuid().ToString("N") + ".db");
            var positions = new List<DBPosition>
            {
                new()
                {
                    Position = 0,
                    Name = "approval-test",
                    DbType = "SQLITE",
                    ConnectString = "Data Source=" + path
                }
            };
            var cash = new DBClientBuilder().useDataBase(positions).doBuild();
            var db = cash.getInstance(0);
            var client = new SailClientBuilder()
                .UseDatabase(db)
                .Build();
            client.UseRunSQL()
                .useDBInit()
                .upsertMode()
                .columnTypeByTag("sail.id", DataFam.Guid)
                .columnTypeByTag("sail.text", DataFam.Text)
                .createTable<ProcessInstanceEntity>();
            return new ApprovalSqliteEnv { Client = client, DbPath = path };
        }

        public string InsertInstance(bool isSubProcess, ProcessStateEnum state)
        {
            var id = Guid.NewGuid().ToString();
            var entity = new ProcessInstanceEntity
            {
                ProcessInstanceId = id,
                ProcessId = "p-approval-test",
                ProcessName = "approval-test",
                Version = "1",
                BizChannel = "scenario",
                BizPK = isSubProcess ? "pk-sub" : "pk-main",
                ProcessState = (short)state,
                InvokedActInstanceId = isSubProcess ? "a0e0e001-5eed-4000-8000-00000000a001" : null,
                InvokedActivityId = isSubProcess ? "Sub_Compliance" : null
            };
            Kit.insert(entity);
            return id;
        }

        public void Dispose()
        {
            try
            {
                if (File.Exists(DbPath))
                    File.Delete(DbPath);
            }
            catch
            {
                // 句柄未释放时留给系统临时目录
            }
        }
    }
}
