using System.Diagnostics;
using sailflow.scenario.core.Abstractions;
using sailflow.scenario.core.Model;
using sailflow.scenario.core.Reporting;

namespace sailflow.scenario.core.Pipeline;

public sealed class ScenarioRunner
{
    readonly IScenarioHost _host;
    readonly IScenarioAssertor _assertor;

    public ScenarioRunner(IScenarioHost host, IScenarioAssertor assertor)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _assertor = assertor ?? throw new ArgumentNullException(nameof(assertor));
    }

    public async Task<ScenarioRunResult> RunAsync(ScenarioPackage package, RunOptions options)
    {
        ArgumentNullException.ThrowIfNull(package);
        ArgumentNullException.ThrowIfNull(options);

        var sw = Stopwatch.StartNew();
        var mode = options.Mode == RunMode.Manual ? "manual" : "auto";
        var dbPath = string.IsNullOrWhiteSpace(options.DbPath)
            ? throw new ArgumentException("RunOptions.DbPath required", nameof(options))
            : Path.GetFullPath(options.DbPath);

        string? phase = "init";
        string? processInstanceId = null;
        try
        {
            _host.EnsureEnvironment(dbPath);
            _host.EnsureProcess(package);
            _host.EnsureSeed(package);

            var ctx = new RunContext
            {
                Package = package,
                DbPath = dbPath,
                Version = string.IsNullOrWhiteSpace(package.Process.Version) ? "1" : package.Process.Version!,
                ActorMap = new Dictionary<string, ScenarioActor>(
                    package.Seed.Actors,
                    StringComparer.OrdinalIgnoreCase)
            };

            phase = "run";
            foreach (var step in package.Steps)
            {
                StepOverrides? overrides = null;
                if (options.Mode == RunMode.Manual)
                {
                    if (options.ManualContinue is null)
                        throw new InvalidOperationException("ManualContinue required when Mode=Manual");
                    overrides = await options.ManualContinue(step).ConfigureAwait(false);
                }

                _host.ExecuteStep(step, overrides, ctx);
                processInstanceId = ctx.ProcessInstanceId;
            }

            phase = "assert";
            var snapshot = _host.CreateSnapshot(ctx);
            var failures = _assertor.Assert(package.Expect, snapshot).ToList();
            var keep = options.Keep || (failures.Count > 0 && package.Options.KeepOnFailure);

            phase = "cleanup";
            if (!keep && !string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
                _host.DeleteInstance(ctx.ProcessInstanceId!, forced: true);

            sw.Stop();
            var result = failures.Count == 0 ? "passed" : "failed";
            return new ScenarioRunResult
            {
                ScenarioId = package.Id,
                Suite = package.Suite,
                Mode = mode,
                Result = result,
                Phase = failures.Count == 0 ? null : "assert",
                DurationMs = sw.ElapsedMilliseconds,
                DbPath = dbPath,
                ProcessInstanceId = ctx.ProcessInstanceId,
                Failures = failures
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            var keep = options.Keep || package.Options.KeepOnFailure;
            if (!keep && !string.IsNullOrWhiteSpace(processInstanceId))
            {
                try { _host.DeleteInstance(processInstanceId!, forced: true); }
                catch { /* keep original error */ }
            }

            return new ScenarioRunResult
            {
                ScenarioId = package.Id,
                Suite = package.Suite,
                Mode = mode,
                Result = "error",
                Phase = phase,
                DurationMs = sw.ElapsedMilliseconds,
                DbPath = dbPath,
                ProcessInstanceId = processInstanceId,
                Message = ex.Message,
                Failures =
                [
                    new AssertFailure
                    {
                        Path = $"phase:{phase}",
                        Message = ex.ToString()
                    }
                ]
            };
        }
    }
}
