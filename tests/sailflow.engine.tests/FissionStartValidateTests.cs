using sailflow.result;
using sailflow.run;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

public sealed class FissionStartValidateTests
{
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
