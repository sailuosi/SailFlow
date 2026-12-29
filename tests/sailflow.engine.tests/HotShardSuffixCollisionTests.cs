using System;
using sailflow.data.HotShard;
using sailflow.hosting;
using Xunit;

namespace sailflow.engine.tests;

public sealed class HotShardSuffixCollisionTests
{
    [Fact]
    public void Sanitize_maps_hyphen_and_underscore_to_same_suffix()
    {
        Assert.Equal("proc_1", LifecycleHotShardRouter.SanitizeSuffix("proc-1", 64));
        Assert.Equal("proc_1", LifecycleHotShardRouter.SanitizeSuffix("proc_1", 64));
    }

    [Fact]
    public void Unique_suffixes_reject_colliding_process_ids()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            LifecycleHotShardRouter.EnsureUniqueSuffixes(new[] { "proc-1", "proc_1" }, 64));
        Assert.Contains("proc-1", ex.Message);
        Assert.Contains("proc_1", ex.Message);
    }

    [Fact]
    public void Unique_suffixes_allow_distinct_ids()
    {
        LifecycleHotShardRouter.EnsureUniqueSuffixes(new[] { "procA", "procB" }, 64);
    }

    [Fact]
    public void Router_ctor_rejects_colliding_whitelist()
    {
        var client = new SailClient();
        client.DataLifecycleOptions.HotShardProcessIds.Add("leave-1");
        client.DataLifecycleOptions.HotShardProcessIds.Add("leave_1");
        Assert.Throws<InvalidOperationException>(() => new LifecycleHotShardRouter(client));
    }
}
