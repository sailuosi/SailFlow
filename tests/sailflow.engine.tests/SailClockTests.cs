using System;
using System.IO;
using mooSQL.config;
using mooSQL.data;
using mooSQL.data.model;
using sailflow.data;
using sailflow.data.Storage;
using sailflow.hosting;
using sailflow.runtime;
using sailflow.runtime.Hosting;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>方言时钟：默认 UTC；宿主可重写为本地时间。</summary>
public sealed class SailClockTests
{
    [Fact]
    public void Default_clock_is_utc()
    {
        var client = new SailClientBuilder()
            .UseDatabase(TempDb())
            .UseSailRuntimeDefaults()
            .Build();
        Assert.IsType<UtcSailClock>(client.Clock);
        Assert.Equal(DateTimeKind.Utc, client.Clock.Now.Kind);
        Assert.True(Math.Abs((DateTime.UtcNow - client.Clock.Now).TotalSeconds) < 5);
    }

    [Fact]
    public void UseLocalClock_follows_datetime_now()
    {
        var client = new SailClientBuilder()
            .UseDatabase(TempDb())
            .UseLocalClock()
            .Build();
        Assert.IsType<LocalSailClock>(client.Clock);
        Assert.Equal(DateTimeKind.Local, client.Clock.Now.Kind);
        Assert.Equal(DateTime.Now.Hour, client.Clock.Now.Hour);
        Assert.True(Math.Abs((DateTime.Now - client.Clock.Now).TotalSeconds) < 5);
    }

    [Fact]
    public void DialectBound_clock_follows_remount()
    {
        var client = new SailClientBuilder().UseDatabase(TempDb()).Build();
        var bound = new DialectBoundSailClock(client);
        Assert.Equal(DateTimeKind.Utc, bound.Now.Kind);
        client.useClock(LocalSailClock.Instance);
        Assert.Equal(DateTimeKind.Local, bound.Now.Kind);
        Assert.Equal(DateTime.Now.Hour, bound.Now.Hour);
    }

    [Fact]
    public void Local_clock_stamps_new_task_active_at()
    {
        using var env = ClockSqliteEnv.Create(local: true);
        var task = env.InsertReadyTask();
        Assert.NotNull(task.ActiveAt);
        Assert.True(Math.Abs((DateTime.Now - task.ActiveAt!.Value).TotalSeconds) < 5);
        Assert.Equal(DateTime.Now.Hour, task.ActiveAt.Value.Hour);
        Assert.Equal(DateTimeKind.Local, env.Client.Clock.Now.Kind);
    }

    [Fact]
    public void Default_clock_stamps_new_task_active_at_utc()
    {
        using var env = ClockSqliteEnv.Create(local: false);
        var task = env.InsertReadyTask();
        Assert.NotNull(task.ActiveAt);
        Assert.True(Math.Abs((DateTime.UtcNow - task.ActiveAt!.Value).TotalSeconds) < 5);
        Assert.Equal(DateTime.UtcNow.Hour, task.ActiveAt.Value.Hour);
    }

    static DBInstance TempDb()
    {
        var path = Path.Combine(Path.GetTempPath(), "sailflow-clock-" + Guid.NewGuid().ToString("N") + ".db");
        var positions = new List<DBPosition>
        {
            new()
            {
                Position = 0,
                Name = "clock-test",
                DbType = "SQLITE",
                ConnectString = "Data Source=" + path
            }
        };
        return new DBClientBuilder().useDataBase(positions).doBuild().getInstance(0);
    }

    sealed class ClockSqliteEnv : IDisposable
    {
        public SailClient Client { get; private init; } = null!;
        public string DbPath { get; private init; } = "";

        public static ClockSqliteEnv Create(bool local)
        {
            var path = Path.Combine(Path.GetTempPath(), "sailflow-clock-" + Guid.NewGuid().ToString("N") + ".db");
            var positions = new List<DBPosition>
            {
                new()
                {
                    Position = 0,
                    Name = "clock-test",
                    DbType = "SQLITE",
                    ConnectString = "Data Source=" + path
                }
            };
            var db = new DBClientBuilder().useDataBase(positions).doBuild().getInstance(0);
            var builder = new SailClientBuilder()
                .UseDatabase(db)
                .UseSailRuntimeDefaults()
                .UseDefaultStorages();
            if (local)
                builder.UseLocalClock();
            var client = builder.Build();
            client.UseRunSQL()
                .useDBInit()
                .upsertMode()
                .columnTypeByTag("sail.id", DataFam.Guid)
                .columnTypeByTag("sail.text", DataFam.Text)
                .createTable<TaskEntity>();
            return new ClockSqliteEnv { Client = client, DbPath = path };
        }

        public TaskEntity InsertReadyTask()
        {
            var kit = Client.UseRunSQL();
            var act = new ActivityInstanceEntity
            {
                ActivityInstanceId = Guid.NewGuid().ToString(),
                ProcessInstanceId = Guid.NewGuid().ToString(),
                ProcessId = "p-clock",
                ActivityId = "UserTask_1",
                ActivityName = "clock",
                BizChannel = "test",
                BizPK = "pk-clock"
            };
            var context = new FlowCommandContext
            {
                UserId = "u1",
                UserName = "tester",
                ProcessId = "p-clock",
                Version = "1",
                ProcessInstanceId = act.ProcessInstanceId,
                BizChannel = "test",
                BizPK = "pk-clock"
            };
            var taskId = Client.ManagerFactory.Tasks.Insert(kit, act, new Performer("u1", "tester"), context);
            var task = Client.Storages.GetRequired<sailflow.storage.ITaskStorage>().GetById(kit, taskId);
            return task;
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
