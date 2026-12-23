using sailflow.assignee;
using sailflow.assignee.Builtin;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>
/// Pick 入参按 Performer.AssigneeRole 分席：主办 null/0，协办 1，知会 2。
/// </summary>
public class PickInputPerformersRoleTests
{
    const string ActivityId = "UserTask_1";

    [Fact]
    public void Unstamped_legacy_bag_all_go_to_host()
    {
        var ctx = Ctx(targetRole: 0, MixedUnstamped());
        var list = PickInputPerformers.FromRequest(ctx);
        Assert.Equal(new[] { "u-host", "u-assist", "u-inform" }, Ids(list));
    }

    [Fact]
    public void Mixed_stamps_host_only_null_or_zero()
    {
        var ctx = Ctx(targetRole: 0, MixedStamped());
        var list = PickInputPerformers.FromRequest(ctx);
        Assert.Equal(new[] { "u-host", "u-host-null" }, Ids(list));
    }

    [Fact]
    public void Mixed_stamps_assist_only_role_1()
    {
        var ctx = Ctx(targetRole: 1, MixedStamped());
        var list = PickInputPerformers.FromRequest(ctx);
        Assert.Equal(new[] { "u-assist" }, Ids(list));
    }

    [Fact]
    public void Mixed_stamps_inform_only_role_2()
    {
        var ctx = Ctx(targetRole: 2, MixedStamped());
        var list = PickInputPerformers.FromRequest(ctx);
        Assert.Equal(new[] { "u-inform" }, Ids(list));
    }

    [Fact]
    public void Unknown_performer_role_is_dropped_for_all_targets()
    {
        var bag = new PerformerList
        {
            Person("u-odd", 9)
        };
        Assert.Empty(PickInputPerformers.FromRequest(Ctx(0, bag)));
        Assert.Empty(PickInputPerformers.FromRequest(Ctx(1, bag)));
        Assert.Empty(PickInputPerformers.FromRequest(Ctx(2, bag)));
    }

    [Fact]
    public void Assist_without_stamp_does_not_steal_host_people()
    {
        var ctx = Ctx(targetRole: 1, MixedUnstamped());
        Assert.Empty(PickInputPerformers.FromRequest(ctx));
    }

    [Fact]
    public void Role_dictionary_still_wins_when_present()
    {
        var ctx = Ctx(targetRole: 1, MixedStamped());
        ctx.Request.NextActivityRolePerformers = new Dictionary<string, IDictionary<int, PerformerList>>
        {
            [ActivityId] = new Dictionary<int, PerformerList>
            {
                [1] = new PerformerList { Person("u-from-role-map", 1) }
            }
        };
        var list = PickInputPerformers.FromRequest(ctx);
        Assert.Equal(new[] { "u-from-role-map" }, Ids(list));
    }

    static AssigneeResolveContext Ctx(int targetRole, PerformerList bag)
    {
        return new AssigneeResolveContext
        {
            Request = new AssigneeInvokeRequest
            {
                ActivityId = ActivityId,
                TargetRole = targetRole,
                NextActivityPerformers = new Dictionary<string, PerformerList>
                {
                    [ActivityId] = bag
                }
            }
        };
    }

    static PerformerList MixedUnstamped() => new()
    {
        Person("u-host", null),
        Person("u-assist", null),
        Person("u-inform", null)
    };

    static PerformerList MixedStamped() => new()
    {
        Person("u-host", 0),
        Person("u-host-null", null),
        Person("u-assist", 1),
        Person("u-inform", 2),
        Person("u-odd", 9)
    };

    static Performer Person(string id, int? role) => new(id, id) { AssigneeRole = role };

    static string[] Ids(PerformerList list) =>
        list.Select(p => p.UserId).ToArray();
}
