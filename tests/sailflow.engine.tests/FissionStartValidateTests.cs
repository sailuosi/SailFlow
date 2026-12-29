using sailflow.result;
using sailflow.run;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

public sealed class FissionStartValidateTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.2")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("0%")]
    [InlineData("101%")]
    public void Invalid_threshold_cannot_start(string raw)
    {
        var context = new FlowCommandContext
        {
            FissionJoinPolicy = "Threshold", FissionThreshold = raw,
            FissionItems = new[] { new FissionItemInput { ItemBizPK = "A" } }
        };
        Assert.False(FissionRuntime.TryValidateStart(context, WfExecutedResult.Default()));
    }

    [Fact]
    public void Explicit_disable_and_configured_limit_override_implicit_start()
    {
        var context = new FlowCommandContext
        {
            FissionEnabled = false,
            FissionItems = new[] { new FissionItemInput { ItemBizPK = "A" }, new FissionItemInput { ItemBizPK = "B" } }
        };
        Assert.False(FissionRuntime.TryValidateStart(context, WfExecutedResult.Default()));
        context.FissionEnabled = true;
        context.FissionMaxItems = 1;
        Assert.False(FissionRuntime.TryValidateStart(context, WfExecutedResult.Default()));
        context.FissionMaxItems = 2;
        Assert.True(FissionRuntime.TryValidateStart(context, WfExecutedResult.Default()));
    }

    [Fact]
    public void Required_empty_list_fails()
    {
        var ctx = new FlowCommandContext { FissionRequired = true };
        var result = WfExecutedResult.Default();
        Assert.False(FissionRuntime.TryValidateStart(ctx, result));
        Assert.Equal(FissionReasonCodes.FissionItemsRequired, result.ValidationCode);
    }

    [Fact]
    public void Duplicate_biz_pk_fails()
    {
        var ctx = new FlowCommandContext
        {
            FissionItems = new[]
            {
                new FissionItemInput { ItemBizPK = "A" },
                new FissionItemInput { ItemBizPK = "A" }
            }
        };
        var result = WfExecutedResult.Default();
        Assert.False(FissionRuntime.TryValidateStart(ctx, result));
        Assert.Equal(FissionReasonCodes.FissionItemBizPkInvalid, result.ValidationCode);
    }

    [Fact]
    public void Over_max_items_fails()
    {
        var items = new List<FissionItemInput>();
        for (var i = 0; i < FissionRuntime.MaxItems + 1; i++)
            items.Add(new FissionItemInput { ItemBizPK = "P" + i });
        var ctx = new FlowCommandContext { FissionItems = items };
        var result = WfExecutedResult.Default();
        Assert.False(FissionRuntime.TryValidateStart(ctx, result));
        Assert.Equal(FissionReasonCodes.FissionLimitExceeded, result.ValidationCode);
    }

    [Fact]
    public void Empty_without_required_ok()
    {
        var ctx = new FlowCommandContext();
        var result = WfExecutedResult.Default();
        Assert.True(FissionRuntime.TryValidateStart(ctx, result));
    }
}
