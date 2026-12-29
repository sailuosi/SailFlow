using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using mooSQL.config;
using mooSQL.data;
using Newtonsoft.Json;
using sailflow.biz.Hosting;
using sailflow.biz.Json;
using sailflow.events;
using sailflow.hooks;
using sailflow.hosting;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>P1-N15 / P2-R1-8：Outbox 快照保留身份；Kit 不依赖某一 JSON 库 Ignore。</summary>
public sealed class OutboxSerializationTests
{
    [Fact]
    public void UseBizJson_mounts_dialect_json()
    {
        var client = new SailClientBuilder()
            .UseDatabase(TempDb())
            .UseBizJson()
            .Build();

        Assert.NotNull(client.Dialect.Json);
        Assert.Same(client.JsonSerializer, client.Dialect.Json);
        Assert.IsType<NewtonsoftJsonSerializer>(client.Dialect.Json);
    }

    [Fact]
    public void Host_can_replace_json_dialect()
    {
        var custom = new StjJsonSerializer();
        var client = new SailClientBuilder()
            .UseDatabase(TempDb())
            .UseJsonSerializer(custom)
            .Build();

        Assert.Same(custom, client.Dialect.Json);
        Assert.Same(custom, client.JsonSerializer);
    }

    [Fact]
    public void Capture_keeps_sign_and_operation_and_drops_kit()
    {
        using var kit = OpenKit();
        var live = LiveContext();
        live.Kit = kit;
        live.FailureException = new InvalidOperationException("boom");
        live.FailureMessage = "boom";

        var snap = FlowHookOutboxPayload.Capture(live);

        Assert.Equal("u-apr", snap.SignId);
        Assert.Equal(FlowOperation.Run, snap.Operation);
        Assert.Equal(EventFireTypeEnum.OnProcessContinued, snap.EventType);
        Assert.Null(snap.Kit);
        Assert.Null(snap.FailureException);
        Assert.Null(snap.FailureMessage);
        Assert.NotNull(live.Kit);
    }

    [Fact]
    public void UseBizJson_serializes_capture_even_when_live_kit_is_set()
    {
        var json = new NewtonsoftJsonSerializer();
        using var kit = OpenKit();
        var live = LiveContext();
        live.Kit = kit;

        var payload = json.Serialize(FlowHookOutboxPayload.Capture(live));
        var back = json.Deserialize<FlowHookContext>(payload);
        FlowHookOutboxPayload.SanitizeReplay(back);

        Assert.DoesNotContain("\"Inner\"", payload, StringComparison.Ordinal);
        Assert.Equal("u-apr", back.SignId);
        Assert.Equal(FlowOperation.Run, back.Operation);
        Assert.Null(back.Kit);
    }

    [Fact]
    public void Stj_dialect_serializes_capture_with_live_kit()
    {
        var json = new StjJsonSerializer();
        using var kit = OpenKit();
        var live = LiveContext();
        live.Kit = kit;

        var payload = json.Serialize(FlowHookOutboxPayload.Capture(live));
        var back = json.Deserialize<FlowHookContext>(payload);

        Assert.Equal("u-apr", back.SignId);
        Assert.Null(back.Kit);
    }

    [Fact]
    public void SanitizeReplay_clears_runtime_fields_and_keeps_identity()
    {
        using var kit = OpenKit();
        var ctx = LiveContext();
        ctx.Kit = kit;
        ctx.FailureMessage = "x";

        FlowHookOutboxPayload.SanitizeReplay(ctx);

        Assert.Null(ctx.Kit);
        Assert.Null(ctx.FailureMessage);
        Assert.Equal("u-apr", ctx.SignId);
        Assert.Equal(FlowOperation.Run, ctx.Operation);
    }

    [Fact]
    public void Newtonsoft_live_kit_still_throws_without_capture()
    {
        using var kit = OpenKit();
        var live = LiveContext();
        live.Kit = kit;
        var json = new NewtonsoftJsonSerializer();

        var ex = Assert.Throws<JsonSerializationException>(() => json.Serialize(live));
        Assert.Contains("Self referencing loop", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    static FlowHookContext LiveContext() => new()
    {
        ProcessInstanceId = "pi-1",
        BizPK = "biz-1",
        TaskId = "t-1",
        SignId = "u-apr",
        SignName = "审批人",
        Operation = FlowOperation.Run,
        EventType = EventFireTypeEnum.OnProcessContinued,
    };

    static SQLBuilder OpenKit()
    {
        var client = new SailClientBuilder()
            .UseDatabase(TempDb())
            .Build();
        return client.UseRunSQL();
    }

    static DBInstance TempDb()
    {
        var path = Path.Combine(Path.GetTempPath(), "sailflow-outbox-ser-" + Guid.NewGuid().ToString("N") + ".db");
        var positions = new List<DBPosition>
        {
            new()
            {
                Position = 0,
                Name = "outbox-ser",
                DbType = "SQLITE",
                ConnectString = "Data Source=" + path
            }
        };
        return new DBClientBuilder().useDataBase(positions).doBuild().getInstance(0);
    }

    sealed class StjJsonSerializer : IJsonSerializer
    {
        public string Serialize(object value) => System.Text.Json.JsonSerializer.Serialize(value);

        public T Deserialize<T>(string json) => System.Text.Json.JsonSerializer.Deserialize<T>(json)!;
    }
}
