using System.Collections.Generic;
using mooSQL.config;
using mooSQL.data;
using mooSQL.data.model;
using sailflow.biz.Approval;
using sailflow.biz.Hosting;
using sailflow.data;
using sailflow.events;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.nextStep;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>审批门面现行能力钉死：路由、范围、Completing、条件袋、上下文。</summary>
public sealed class SailApprovalBusinessFacadeTests
{
    [Fact]
    public void Registry_TryGet_is_case_insensitive_and_miss_returns_null()
    {
        var registry = new SailApprovalBusinessRegistry([new ChannelBusiness("Leave")]);
        Assert.NotNull(registry.TryGet("leave"));
        Assert.Null(registry.TryGet("other"));
        Assert.Null(registry.TryGet(" "));
        Assert.Equal(["Leave"], registry.RegisteredCodes);
    }

    [Fact]
    public void Registry_GetRequired_throws_when_missing()
    {
        var registry = new SailApprovalBusinessRegistry([new ChannelBusiness("Leave")]);
        var ex = Assert.Throws<InvalidOperationException>(() => registry.GetRequired("risk"));
        Assert.Contains("risk", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Leave", registry.GetRequired("leave").BizChannel);
    }

    [Fact]
    public void Registry_skips_empty_BizChannel()
    {
        var registry = new SailApprovalBusinessRegistry([new ChannelBusiness(""), new ChannelBusiness("Leave")]);
        Assert.Equal(["Leave"], registry.RegisteredCodes);
        Assert.Null(registry.TryGet(""));
    }

    [Fact]
    public void Obsolete_FormCode_defaults_to_BizChannel()
    {
        ISailApprovalBusiness handler = new ChannelBusiness("risk");
#pragma warning disable CS0618
        Assert.Equal("risk", handler.FormCode);
#pragma warning restore CS0618
        Assert.Equal("risk", handler.BizChannel);
    }

    [Fact]
    public void Context_ToRunner_prefers_BizChannel_then_falls_back_to_FormCode()
    {
        var preferred = new SailApprovalBusinessContext
        {
            BizChannel = "channel-a",
            BizPK = "pk1"
        };
#pragma warning disable CS0618
        preferred.FormCode = "legacy";
#pragma warning restore CS0618
        Assert.Equal("channel-a", preferred.ToRunner().BizChannel);

        var fallback = new SailApprovalBusinessContext { BizPK = "pk2" };
#pragma warning disable CS0618
        fallback.FormCode = "legacy";
#pragma warning restore CS0618
        Assert.Equal("legacy", fallback.ToRunner().BizChannel);
    }

    [Fact]
    public void Completing_unknown_or_empty_channel_passes()
    {
        var handler = new RecordingCompleting("risk");
        var gate = new SailApprovalCompletingGate([handler]);

        Assert.True(gate.Validate(new FlowHookContext
        {
            Operation = FlowOperation.Run,
            BizChannel = "other"
        }).IsOk);
        Assert.True(gate.Validate(new FlowHookContext
        {
            Operation = FlowOperation.Run,
            BizChannel = ""
        }).IsOk);
        Assert.False(handler.Called);
    }

    [Fact]
    public void Completing_skips_Start_and_hits_Run()
    {
        var handler = new RecordingCompleting("risk");
        var gate = new SailApprovalCompletingGate([handler]);

        Assert.True(gate.Validate(new FlowHookContext
        {
            Operation = FlowOperation.Start,
            BizChannel = "risk"
        }).IsOk);
        Assert.False(handler.Called);

        Assert.True(gate.Validate(new FlowHookContext
        {
            Operation = FlowOperation.Run,
            BizChannel = "risk"
        }).IsOk);
        Assert.True(handler.Called);
    }

    [Fact]
    public void Completing_Reject_blocks_and_null_means_Ok()
    {
        var reject = new RejectingBusiness();
        var gate = new SailApprovalCompletingGate([reject]);
        var blocked = gate.Validate(new FlowHookContext
        {
            Operation = FlowOperation.Run,
            BizChannel = reject.BizChannel,
            BizPK = "pk"
        });
        Assert.False(blocked.IsOk);
        Assert.Equal("APPROVAL_BLOCK", blocked.Code);

        var silent = new ChannelBusiness("silent");
        var ok = new SailApprovalCompletingGate([silent]).Validate(new FlowHookContext
        {
            Operation = FlowOperation.Run,
            BizChannel = "silent"
        });
        Assert.True(ok.IsOk);
    }

    [Fact]
    public void Completing_throw_propagates()
    {
        var gate = new SailApprovalCompletingGate([new ThrowingCompletingBusiness()]);
        var ex = Assert.Throws<InvalidOperationException>(() =>
            gate.Validate(new FlowHookContext
            {
                Operation = FlowOperation.Run,
                BizChannel = "risk"
            }));
        Assert.Contains("completing boom", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Completing_empty_GroupCode_misses_scope()
    {
        var handler = new RecordingCompleting("risk") { GroupCodesOverride = ["dangRisk"] };
        var gate = new SailApprovalCompletingGate([handler]);
        Assert.True(gate.Validate(new FlowHookContext
        {
            Operation = FlowOperation.Run,
            BizChannel = "risk",
            GroupCode = ""
        }).IsOk);
        Assert.False(handler.Called);
    }

    [Fact]
    public void Completing_scope_AppTypes_and_ProcessIds()
    {
        var handler = new ScopedAppProcessBusiness();
        var gate = new SailApprovalCompletingGate([handler]);

        Assert.True(gate.Validate(new FlowHookContext
        {
            Operation = FlowOperation.Run,
            BizChannel = handler.BizChannel,
            AppType = "hr",
            ProcessId = "p-other"
        }).IsOk);
        Assert.False(handler.Called);

        Assert.True(gate.Validate(new FlowHookContext
        {
            Operation = FlowOperation.Run,
            BizChannel = handler.BizChannel,
            AppType = "oa",
            ProcessId = "p-leave"
        }).IsOk);
        Assert.True(handler.Called);
    }

    [Fact]
    public void Lifecycle_skips_empty_channel_unknown_channel_and_empty_pk()
    {
        using var env = ApprovalSqliteEnv.Create();
        var handler = new RecordingLifecycle("scenario");
        var hook = new SailApprovalBusinessLifecycleHook([handler]);
        var mainId = env.InsertInstance(ProcessStateEnum.Completed);

        hook.Handle(new FlowHookContext
        {
            Kit = env.Kit,
            BizChannel = "",
            BizPK = "pk-main",
            ProcessInstanceId = mainId,
            EventType = EventFireTypeEnum.OnProcessCompleted
        });
        hook.Handle(new FlowHookContext
        {
            Kit = env.Kit,
            BizChannel = "other",
            BizPK = "pk-main",
            ProcessInstanceId = mainId,
            EventType = EventFireTypeEnum.OnProcessCompleted
        });
        hook.Handle(new FlowHookContext
        {
            Kit = env.Kit,
            BizChannel = "scenario",
            BizPK = "",
            ProcessInstanceId = mainId,
            EventType = EventFireTypeEnum.OnProcessCompleted
        });
        Assert.False(handler.FinishCalled);
    }

    [Fact]
    public void Lifecycle_GroupCodes_AppTypes_ProcessIds_must_hit()
    {
        using var env = ApprovalSqliteEnv.Create();
        var handler = new RecordingScopedLifecycle();
        var hook = new SailApprovalBusinessLifecycleHook([handler]);
        var mainId = env.InsertInstance(ProcessStateEnum.Completed);

        hook.Handle(FinishCtx(env, mainId, group: "other", app: "oa", processId: "p-leave"));
        hook.Handle(FinishCtx(env, mainId, group: "approval-facade", app: "hr", processId: "p-leave"));
        hook.Handle(FinishCtx(env, mainId, group: "approval-facade", app: "oa", processId: "p-other"));
        Assert.False(handler.FinishCalled);

        hook.Handle(FinishCtx(env, mainId, group: "approval-facade", app: "oa", processId: "p-leave"));
        Assert.True(handler.FinishCalled);
        Assert.Equal(ApprovalOutcomeCodes.Approved, handler.LastOutcome);
    }

    [Fact]
    public void Lifecycle_aborted_and_reversed_callbacks()
    {
        using var env = ApprovalSqliteEnv.Create();
        var handler = new RecordingLifecycle("scenario");
        var hook = new SailApprovalBusinessLifecycleHook([handler]);

        var abortedId = env.InsertInstance(ProcessStateEnum.Terminated);
        hook.Handle(new FlowHookContext
        {
            Kit = env.Kit,
            BizChannel = "scenario",
            BizPK = "pk-main",
            ProcessInstanceId = abortedId,
            EventType = EventFireTypeEnum.OnProcessTerminated
        });
        Assert.True(handler.AbortedCalled);
        Assert.Equal(ApprovalAbortKind.Terminate, handler.LastAbort);

        var reversedId = env.InsertInstance(ProcessStateEnum.Running);
        hook.Handle(new FlowHookContext
        {
            Kit = env.Kit,
            BizChannel = "scenario",
            BizPK = "pk-main",
            ProcessInstanceId = reversedId,
            EventType = EventFireTypeEnum.OnProcessReversed
        });
        Assert.True(handler.ReversedCalled);
    }

    [Fact]
    public void useApprovalBusiness_prepare_honors_GroupCodes_and_ProcessIds()
    {
        var client = new SailClient();
        client.useApprovalBusiness([new ScopedPrepareBusiness()]);

        var missGroup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        client.NextStepRoute.Prepare(new NextStepRouteContext
        {
            BizChannel = "risk",
            GroupCode = "other",
            ProcessId = "p-risk",
            Conditions = missGroup
        });
        Assert.Empty(missGroup);

        var missPid = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        client.NextStepRoute.Prepare(new NextStepRouteContext
        {
            BizChannel = "risk",
            GroupCode = "approval-facade",
            ProcessId = "p-other",
            Conditions = missPid
        });
        Assert.Empty(missPid);

        var hit = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        client.NextStepRoute.Prepare(new NextStepRouteContext
        {
            BizChannel = "risk",
            GroupCode = "approval-facade",
            ProcessId = "p-risk",
            Conditions = hit
        });
        Assert.Equal("1", hit["scoped"]);
    }

    [Fact]
    public void useApprovalBusiness_second_attach_throws()
    {
        var client = new SailClient();
        client.useApprovalBusiness([new ChannelBusiness("demo")]);
        var ex = Assert.Throws<InvalidOperationException>(() =>
            client.useApprovalBusiness([new ChannelBusiness("demo2")]));
        Assert.Contains("already registered", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    static FlowHookContext FinishCtx(
        ApprovalSqliteEnv env,
        string processInstanceId,
        string group,
        string app,
        string processId)
        => new()
        {
            Kit = env.Kit,
            BizChannel = "risk",
            BizPK = "pk-main",
            ProcessInstanceId = processInstanceId,
            ProcessId = processId,
            GroupCode = group,
            AppType = app,
            EventType = EventFireTypeEnum.OnProcessCompleted
        };

    sealed class ChannelBusiness(string channel) : SailApprovalBusinessBase
    {
        public override string BizChannel => channel;
    }

    sealed class RecordingCompleting(string channel) : SailApprovalBusinessBase
    {
        public override string BizChannel => channel;
        public string[]? GroupCodesOverride { get; init; }
        public override string[]? GroupCodes => GroupCodesOverride;
        public bool Called { get; private set; }

        public override HookResult? OnCompleting(FlowOperation operation, SailApprovalBusinessContext ctx)
        {
            Called = true;
            return HookResult.Ok();
        }
    }

    sealed class ThrowingCompletingBusiness : SailApprovalBusinessBase
    {
        public override string BizChannel => "risk";

        public override HookResult? OnCompleting(FlowOperation operation, SailApprovalBusinessContext ctx)
            => throw new InvalidOperationException("completing boom");
    }

    sealed class RejectingBusiness : SailApprovalBusinessBase
    {
        public override string BizChannel => "risk";

        public override HookResult? OnCompleting(FlowOperation operation, SailApprovalBusinessContext ctx)
            => HookResult.Reject("blocked by approval facade", "APPROVAL_BLOCK");
    }

    sealed class ScopedAppProcessBusiness : SailApprovalBusinessBase
    {
        public override string BizChannel => "risk";
        public override string[]? AppTypes => ["oa"];
        public override string[]? ProcessIds => ["p-leave"];
        public bool Called { get; private set; }

        public override HookResult? OnCompleting(FlowOperation operation, SailApprovalBusinessContext ctx)
        {
            Called = true;
            return HookResult.Ok();
        }
    }

    sealed class RecordingLifecycle(string channel) : SailApprovalBusinessBase
    {
        public override string BizChannel => channel;
        public bool FinishCalled { get; private set; }
        public bool AbortedCalled { get; private set; }
        public bool ReversedCalled { get; private set; }
        public ApprovalAbortKind? LastAbort { get; private set; }

        public override void OnFinish(SailApprovalBusinessContext ctx) => FinishCalled = true;

        public override void OnAborted(SailApprovalBusinessContext ctx)
        {
            AbortedCalled = true;
            LastAbort = ctx.AbortKind;
        }

        public override void OnReversed(SailApprovalBusinessContext ctx) => ReversedCalled = true;
    }

    sealed class RecordingScopedLifecycle : SailApprovalBusinessBase
    {
        public override string BizChannel => "risk";
        public override string[]? GroupCodes => ["approval-facade"];
        public override string[]? AppTypes => ["oa"];
        public override string[]? ProcessIds => ["p-leave"];
        public bool FinishCalled { get; private set; }
        public string? LastOutcome { get; private set; }

        public override void OnFinish(SailApprovalBusinessContext ctx)
        {
            FinishCalled = true;
            LastOutcome = ctx.Outcome;
        }
    }

    sealed class ScopedPrepareBusiness : SailApprovalBusinessBase
    {
        public override string BizChannel => "risk";
        public override string[]? GroupCodes => ["approval-facade"];
        public override string[]? ProcessIds => ["p-risk"];

        public override void OnNextStepPrepare(NextStepRouteBuilder route)
            => route.IfCondition<ScopedPrepare>(40);
    }

    sealed class ScopedPrepare : NextStepPrepare
    {
        protected override void Contribute(NextStepRouteContext ctx)
            => Set(ctx, "scoped", "1");
    }

    sealed class ApprovalSqliteEnv : IDisposable
    {
        public required SailClient Client { get; init; }
        public required string DbPath { get; init; }
        public SQLBuilder Kit => Client.UseRunSQL();

        public static ApprovalSqliteEnv Create()
        {
            var path = Path.Combine(Path.GetTempPath(), "sailflow-approval-facade-" + Guid.NewGuid().ToString("N") + ".db");
            var positions = new List<DBPosition>
            {
                new()
                {
                    Position = 0,
                    Name = "approval-facade-test",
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

        public string InsertInstance(ProcessStateEnum state)
        {
            var id = Guid.NewGuid().ToString();
            Kit.insert(new ProcessInstanceEntity
            {
                ProcessInstanceId = id,
                ProcessId = "p-leave",
                ProcessName = "approval-facade",
                Version = "1",
                BizChannel = "scenario",
                BizPK = "pk-main",
                ProcessState = (short)state
            });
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
            }
        }
    }
}
