using sailflow.assignee;
using sailflow.assignee.Builtin;
using sailflow.data;
using sailflow.hosting;
using sailflow.scenario.engine;
using sailflow.storage;
using sailflow.utils;
using Xunit;

namespace sailflow.scenario.tests;

[Collection(ScenarioSuiteCollection.Name)]
public sealed class ProxyChainCloseTests
{
    [Fact]
    public void Side_close_is_scoped_to_open_approvers_in_the_same_activity()
    {
        SailClient? client = null;
        var host = new EngineScenarioHost { OnClientReady = c => client = c };
        host.EnsureEnvironment(Path.Combine(ScenarioPaths.RunsRoot, "proxy-chain.db"));
        var sail = Assert.IsType<SailClient>(client);
        var store = sail.Storages.GetRequired<ITaskStorage>();
        using var kit = sail.UseRunSQL();
        kit.beginTransaction();
        try
        {
            var pi = Guid.NewGuid().ToString();
            string Activity() => sail.Storages.GetRequired<IActivityInstanceStorage>().Insert(kit,
                new ActivityInstanceEntity { ProcessInstanceId = pi, ActivityId = "review" });
            var id = Activity();
            string Add(string user, string? proxy = null, int role = 0, string? activity = null,
                TaskStateEnum state = TaskStateEnum.Waiting) => store.Insert(kit, new TaskEntity
                {
                    ProcessInstanceId = pi, ActivityInstanceId = activity ?? id, ActivityId = "review",
                    TaskState = (short)state, SignId = user, ProxySignId = proxy, AssigneeRole = role,
                    Weight = 1m, RecordStatusInvalid = 0
                });

            TaskEntity Read(string key) => store.GetById(kit, key);
            void ClosePeers(string key)
            {
                var completed = Read(key);
                var ctx = new FlowCommandContext { ProcessInstanceId = pi, UserId = completed.SignId, TaskId = key };
                sail.ManagerFactory.Tasks.CloseProxyChainOpenTasks(kit, completed, ctx);
            }
            void AssertProxyTaken(string key)
            {
                var row = Read(key);
                Assert.Equal((short)TaskStateEnum.Closed, row.TaskState);
                Assert.Equal(TaskEndTypes.ProxyTaken, row.EndType);
                Assert.Equal(1m, row.Weight);
            }

            var completed = Add("A", state: TaskStateEnum.Completed);
            var agent = Add("B", "A", state: TaskStateEnum.Reading);
            var unrelated = Add("D");
            var assist = Add("E", "A", role: 1);
            var inform = Add("F", "A", role: 2);
            var other = Add("G", "A", activity: Activity());
            ClosePeers(completed);
            AssertProxyTaken(agent);
            Assert.Equal((short)TaskStateEnum.Completed, Read(completed).TaskState);
            foreach (var key in new[] { unrelated, assist, inform, other })
                Assert.Equal((short)TaskStateEnum.Waiting, Read(key).TaskState);

            id = Activity();
            var root = Add("A");
            var sibling = Add("C", "A");
            ClosePeers(Add("B", "A", state: TaskStateEnum.Completed));
            AssertProxyTaken(root);
            AssertProxyTaken(sibling);

            void AssertWaiting(string key)
            {
                var row = Read(key);
                Assert.Equal((short)TaskStateEnum.Waiting, row.TaskState);
                Assert.True(string.IsNullOrEmpty(row.EndType));
            }

            id = Activity();
            var duplicate = Add("A");
            ClosePeers(Add("A", state: TaskStateEnum.Completed));
            AssertWaiting(duplicate);

            id = Activity();
            var middle = Add("B", "A");
            var indirect = Add("C", "B");
            var first = Add("A", state: TaskStateEnum.Completed);
            var seats = new[] { first, middle, indirect }.Select(Read).Select(row =>
                new LeaveSeatSnapshot { SignId = row.SignId, ProxySignId = row.ProxySignId }).ToArray();
            Assert.Equal("A", EffectiveWeightHelper.GetWeightRoot(seats, seats[2])?.SignId);
            ClosePeers(first);
            AssertProxyTaken(middle);
            AssertProxyTaken(indirect);

            id = Activity();
            var x = Add("X");
            var a = Add("A");
            var otherRoot = Add("A", "X");
            ClosePeers(Add("B", "A", state: TaskStateEnum.Completed));
            AssertWaiting(a);
            AssertWaiting(otherRoot);
            AssertWaiting(x);

            id = Activity();
            var top = Add("A");
            var next = Add("B", "A");
            ClosePeers(Add("C", "B", state: TaskStateEnum.Completed));
            AssertProxyTaken(top);
            AssertProxyTaken(next);

            id = Activity();
            var cycle = Add("B", "A");
            ClosePeers(Add("A", "B", state: TaskStateEnum.Completed));
            AssertWaiting(cycle);

            id = Activity();
            var orphan = Add("B", "missing");
            ClosePeers(Add("C", "missing", state: TaskStateEnum.Completed));
            AssertWaiting(orphan);

            void Leave(string key)
            {
                var activity = sail.ManagerFactory.Activities.GetById(kit, id);
                var user = Read(key).SignId;
                sail.ManagerFactory.Tasks.CloseOpenApproverTasksOnActivity(kit, activity,
                    new FlowCommandContext { UserId = user, TaskId = key, ProcessInstanceId = pi },
                    completedSignId: user);
            }

            id = Activity();
            var one = Add("A");
            var two = Add("A");
            var winner = Add("B", "A", state: TaskStateEnum.Completed);
            ClosePeers(winner);
            AssertWaiting(one);
            AssertWaiting(two);
            Leave(winner);
            foreach (var key in new[] { one, two })
            {
                Assert.Equal((short)TaskStateEnum.Closed, Read(key).TaskState);
                Assert.Equal(TaskEndTypes.RaceTaken, Read(key).EndType);
            }

            id = Activity();
            var owner = Add("A");
            var sameRoot = Add("C", "A");
            var competitor = Add("D");
            Leave(Add("B", "A", state: TaskStateEnum.Completed));
            AssertProxyTaken(owner);
            AssertProxyTaken(sameRoot);
            Assert.Equal(TaskEndTypes.RaceTaken, Read(competitor).EndType);
        }
        finally
        {
            kit.rollback();
        }
    }
}
