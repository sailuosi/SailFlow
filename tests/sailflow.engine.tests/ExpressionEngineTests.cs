using System.IO;
using mooSQL.config;
using mooSQL.data;
using sailflow.biz.Hosting;
using sailflow.data;
using sailflow.expr;
using sailflow.hosting;
using sailflow.hub.BusinessRule;
using sailflow.hub.Expr;
using sailflow.hub.Hosting;
using sailflow.nextStep;
using sailflow.runtime.Hosting;
using sailflow.runtime.NextStep;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>表达式能力体插槽、后注册覆盖、连线适配与未挂载失败。</summary>
public sealed class ExpressionEngineTests
{
    [Fact]
    public void Later_UseExpressionEngine_overwrites_earlier()
    {
        var first = new FixedExpressionEngine(false);
        var second = new FixedExpressionEngine(true);
        var client = new SailClientBuilder()
            .UseDatabase(TempDb())
            .UseExpressionEngine(first)
            .UseExpressionEngine(second)
            .Build();

        Assert.Same(second, client.Expressions);
        Assert.True(client.GetExpressionsRequired().EvaluateBoolean("x==1", new Dictionary<string, string>()));
    }

    [Fact]
    public void UseBizRuntimeDefaults_mounts_linq_engine()
    {
        var client = new SailClientBuilder()
            .UseDatabase(TempDb())
            .UseBizRuntimeDefaults()
            .Build();

        Assert.IsType<LinqExpressionEngine>(client.Expressions);
        Assert.False(client.Expressions.EvaluateBoolean(
            "level==\"3\"",
            new Dictionary<string, string> { ["level"] = "1" }));
    }

    [Fact]
    public void NextStep_evaluator_uses_overridden_engine()
    {
        var fake = new FixedExpressionEngine(true);
        var client = new SailClientBuilder()
            .UseDatabase(TempDb())
            .UseSailRuntimeDefaults()
            .UseBizExpressions()
            .UseExpressionEngine(fake)
            .Build();

        var evaluator = new LinqDynamicConditionEvaluator();
        var hit = evaluator.TryEvaluate(new ConditionEvaluateContext
        {
            Sail = client,
            Expression = "level==\"3\"",
            Variables = new Dictionary<string, string> { ["level"] = "1" }
        });
        Assert.True(hit);
        Assert.Same(fake, client.Expressions);
    }

    [Fact]
    public void NextStep_evaluator_throws_when_engine_missing()
    {
        var client = new SailClientBuilder()
            .UseDatabase(TempDb())
            .UseSailRuntimeDefaults()
            .Build();

        Assert.Null(client.Expressions);
        var evaluator = new LinqDynamicConditionEvaluator();
        var ex = Assert.Throws<InvalidOperationException>(() =>
            evaluator.TryEvaluate(new ConditionEvaluateContext
            {
                Sail = client,
                Expression = "1==1",
                Variables = new Dictionary<string, string>()
            }));
        Assert.Contains("IExpressionEngine", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BindingsJson_when_uses_mounted_engine_and_fails_without_it()
    {
        var rule = new BindingsJsonRuleEngine();
        var set = new RuleSetEntity
        {
            RuleContent = "{\"rules\":[{\"when\":\"level==\\\"3\\\"\",\"set\":{\"route\":\"high\"}}]}"
        };
        var vars = new Dictionary<string, object> { ["level"] = "3" };

        var missing = rule.Execute(set, vars);
        Assert.False(missing.IsSuccess);
        Assert.Contains("IExpressionEngine", missing.Message, StringComparison.Ordinal);

        rule.UseExpressions(new LinqExpressionEngine());
        var hit = rule.Execute(set, vars);
        Assert.True(hit.IsSuccess);
        Assert.Equal("high", hit.OutputVariables["route"]?.ToString());

        var miss = rule.Execute(set, new Dictionary<string, object> { ["level"] = "1" });
        Assert.True(miss.IsSuccess);
        Assert.False(miss.OutputVariables.ContainsKey("route"));
    }

    [Fact]
    public void UseBizRules_binds_expressions_into_bindingsJson()
    {
        var client = new SailClientBuilder()
            .UseDatabase(TempDb())
            .UseBizRules()
            .Build();

        Assert.NotNull(client.Expressions);
        Assert.True(client.RuleEngines.TryGet("bindingsJson", out var engine));
        var result = engine.Execute(
            new RuleSetEntity
            {
                RuleContent = "{\"rules\":[{\"when\":\"days>1\",\"set\":{\"ok\":\"1\"}}]}"
            },
            new Dictionary<string, object> { ["days"] = "5" });
        Assert.True(result.IsSuccess);
        Assert.Equal("1", result.OutputVariables["ok"]?.ToString());
    }

    static DBInstance TempDb()
    {
        var path = Path.Combine(Path.GetTempPath(), "sailflow-expr-" + Guid.NewGuid().ToString("N") + ".db");
        var positions = new List<DBPosition>
        {
            new()
            {
                Position = 0,
                Name = "expr-test",
                DbType = "SQLITE",
                ConnectString = "Data Source=" + path
            }
        };
        return new DBClientBuilder().useDataBase(positions).doBuild().getInstance(0);
    }

    sealed class FixedExpressionEngine : IExpressionEngine
    {
        readonly bool _value;
        public FixedExpressionEngine(bool value) => _value = value;
        public bool EvaluateBoolean(string expression, IDictionary<string, string> variables) => _value;
        public object Evaluate(string expression, IDictionary<string, string> variables) => _value;
        public T Evaluate<T>(string expression, IDictionary<string, string> variables)
            => (T)Convert.ChangeType(_value, typeof(T));
        public string Interpolate(string expression, IDictionary<string, string> variables)
            => _value ? "true" : "false";
    }
}
