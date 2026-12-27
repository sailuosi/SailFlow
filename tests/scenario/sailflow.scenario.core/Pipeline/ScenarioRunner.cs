using System.Diagnostics;
using System.Text.Json;
using sailflow.scenario.core.Abstractions;
using sailflow.scenario.core.Loading;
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

            ApplySnapshotAttach(package, options, ctx);
            processInstanceId = ctx.ProcessInstanceId;

            // 执行前现场（附着续跑时有实例；全新 start 时仅 seed）
            var beforeSnap = _host.CreateSnapshot(ctx);
            var sceneBefore = CloneScene(beforeSnap.Scene ?? BuildEmptyScene("before", ctx), "before");

            var steps = SelectSteps(package, options);
            phase = "run";
            foreach (var step in steps)
            {
                StepOverrides? overrides = null;
                if (options.Mode == RunMode.Manual)
                {
                    if (options.ManualContinue is null)
                        throw new InvalidOperationException("ManualContinue required when Mode=Manual");
                    overrides = await options.ManualContinue(step).ConfigureAwait(false);
                }

                try
                {
                    _host.ExecuteStep(step, overrides, ctx);
                    ctx.StepOutcomes.Add(new StepOutcomeRecord
                    {
                        StepId = step.Id,
                        Verb = step.Verb,
                        Success = true
                    });
                }
                catch (Exception ex) when (step.AllowFailure)
                {
                    var failed = ex as ScenarioStepFailedException;
                    ctx.StepOutcomes.Add(new StepOutcomeRecord
                    {
                        StepId = step.Id,
                        Verb = step.Verb,
                        Success = false,
                        ErrorCode = failed?.ErrorCode,
                        ReasonCode = failed?.ReasonCode,
                        Message = ex.Message
                    });
                    ctx.LogLines.Add($"step:{step.Verb} allowFailure: {ex.Message}");
                }

                processInstanceId = ctx.ProcessInstanceId;
            }

            phase = "assert";
            var snapshot = _host.CreateSnapshot(ctx);
            // Host 可能把日志写在共享收集器；合并到 snapshot，并附带 stepOutcomes
            snapshot = new ScenarioSnapshot
            {
                ProcessInstanceId = snapshot.ProcessInstanceId,
                ProcessStatus = snapshot.ProcessStatus,
                ProcessStateCode = snapshot.ProcessStateCode,
                OpenTasks = snapshot.OpenTasks,
                LeftSeats = snapshot.LeftSeats,
                TrackVerbs = snapshot.TrackVerbs,
                CommandTrackVerbs = snapshot.CommandTrackVerbs,
                InvalidForwardFrom = snapshot.InvalidForwardFrom,
                InvalidRunFrom = snapshot.InvalidRunFrom,
                ActorUserIds = snapshot.ActorUserIds,
                LogLines = snapshot.LogLines.Count > 0 ? snapshot.LogLines : ctx.LogLines.ToList(),
                Traces = snapshot.Traces,
                Scene = snapshot.Scene,
                StepOutcomes = ctx.StepOutcomes.ToList(),
                Queries = snapshot.Queries
            };

            var sceneAfter = CloneScene(snapshot.Scene ?? BuildEmptyScene("after", ctx), "after");

            var failures = _assertor.Assert(package.Expect, snapshot).ToList();
            var keep = options.Keep || (failures.Count > 0 && package.Options.KeepOnFailure);

            phase = "cleanup";
            if (!keep && !string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
                _host.DeleteInstance(ctx.ProcessInstanceId!, forced: true);

            MaybeWriteSnapshot(options, package, ctx, dbPath);

            sw.Stop();
            var result = failures.Count == 0 ? "passed" : "failed";
            return BuildResult(package, mode, result, failures.Count == 0 ? null : "assert",
                sw.ElapsedMilliseconds, dbPath, ctx, failures, keep, snapshot.LogLines, snapshot.Traces,
                sceneBefore, sceneAfter);
        }
        catch (Exception ex)
        {
            sw.Stop();
            var keep = options.Keep || package.Options.KeepOnFailure;
            SceneView? sceneAfterErr = null;
            try
            {
                if (!string.IsNullOrWhiteSpace(processInstanceId))
                {
                    // 尽量留下失败现场；ctx 可能未完整
                    var errCtx = new RunContext
                    {
                        Package = package,
                        DbPath = dbPath,
                        ProcessInstanceId = processInstanceId
                    };
                    sceneAfterErr = _host.CreateSnapshot(errCtx).Scene;
                }
            }
            catch { /* ignore */ }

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
                WorkbenchHint = keep && !string.IsNullOrWhiteSpace(processInstanceId)
                    ? FormatWorkbenchHint(dbPath, processInstanceId!)
                    : null,
                SceneAfter = sceneAfterErr,
                Failures =
                [
                    new AssertFailure
                    {
                        Path = $"phase:{phase}",
                        Expected = "",
                        Actual = ex.Message,
                        Message = ex.ToString()
                    }
                ]
            };
        }
    }

    static SceneView BuildEmptyScene(string phase, RunContext ctx)
    {
        var actors = ctx.ActorMap.Select(kv => new SceneField
        {
            Key = kv.Key,
            Value = $"{kv.Value.UserName ?? kv.Value.UserId} ({kv.Value.UserId})"
        }).ToList();
        return new SceneView
        {
            Phase = phase,
            ProcessInstanceId = ctx.ProcessInstanceId,
            BizPK = ctx.BizPK,
            Summary = string.IsNullOrWhiteSpace(ctx.ProcessInstanceId) ? "尚无流程实例" : "仅有实例号",
            SeedActors = actors,
            ProcessFields =
            [
                new SceneField { Key = "流程实例", Value = ctx.ProcessInstanceId ?? "—" },
                new SceneField { Key = "业务主键", Value = ctx.BizPK ?? "—" },
                new SceneField { Key = "流程定义", Value = $"{ctx.ProcessId ?? "—"} / {ctx.Version}" }
            ]
        };
    }

    static SceneView CloneScene(SceneView src, string phase) => new()
    {
        Phase = phase,
        ProcessInstanceId = src.ProcessInstanceId,
        ProcessStatus = src.ProcessStatus,
        BizPK = src.BizPK,
        Summary = src.Summary,
        ProcessFields = src.ProcessFields.ToList(),
        OpenTasks = src.OpenTasks.ToList(),
        Tasks = src.Tasks.ToList(),
        Activities = src.Activities.ToList(),
        Tracks = src.Tracks.ToList(),
        SeedActors = src.SeedActors.ToList()
    };

    static void ApplySnapshotAttach(ScenarioPackage package, RunOptions options, RunContext ctx)
    {
        ScenarioSnapshotPayload? payload = null;
        if (!string.IsNullOrWhiteSpace(package.ResolvedSnapshotFile))
            payload = ScenarioLoader.LoadSnapshotPayload(package.ResolvedSnapshotFile!);

        var pi = options.AttachProcessInstanceId
                 ?? package.Snapshot?.ProcessInstanceId
                 ?? payload?.ProcessInstanceId;
        if (string.IsNullOrWhiteSpace(pi))
            return;

        ctx.ProcessInstanceId = pi.Trim();
        ctx.ProcessId = FirstNonEmpty(
            package.Snapshot?.ProcessId,
            payload?.ProcessId,
            package.Process.ProcessId,
            ctx.ProcessId);
        ctx.Version = FirstNonEmpty(
            package.Snapshot?.Version,
            payload?.Version,
            package.Process.Version,
            ctx.Version) ?? "1";
        ctx.BizPK = FirstNonEmpty(package.Snapshot?.BizPk, payload?.BizPk, ctx.BizPK);
    }

    static List<ScenarioStep> SelectSteps(ScenarioPackage package, RunOptions options)
    {
        var steps = package.Steps ?? [];
        var from = options.FromStep ?? package.Snapshot?.FromStep;
        if (string.IsNullOrWhiteSpace(from))
            return steps;

        var idx = steps.FindIndex(s => string.Equals(s.Id, from, StringComparison.OrdinalIgnoreCase));
        if (idx < 0)
            throw new InvalidOperationException($"fromStep '{from}' not found in scenario.steps[].id");
        return steps.Skip(idx).ToList();
    }

    static void MaybeWriteSnapshot(RunOptions options, ScenarioPackage package, RunContext ctx, string dbPath)
    {
        if (string.IsNullOrWhiteSpace(options.WriteSnapshotPath)
            || string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            return;

        ScenarioLoader.WriteSnapshotPayload(options.WriteSnapshotPath!, new ScenarioSnapshotPayload
        {
            ProcessInstanceId = ctx.ProcessInstanceId,
            ProcessId = ctx.ProcessId,
            Version = ctx.Version,
            BizPk = ctx.BizPK,
            DbPath = dbPath,
            ScenarioId = package.Id,
            Suite = package.Suite
        });
    }

    static ScenarioRunResult BuildResult(
        ScenarioPackage package,
        string mode,
        string result,
        string? phase,
        long ms,
        string dbPath,
        RunContext ctx,
        List<AssertFailure> failures,
        bool keep,
        IReadOnlyList<string> logLines,
        IReadOnlyList<AssertFailure>? traces = null,
        SceneView? sceneBefore = null,
        SceneView? sceneAfter = null)
    {
        return new ScenarioRunResult
        {
            ScenarioId = package.Id,
            Suite = package.Suite,
            Mode = mode,
            Result = result,
            Phase = phase,
            DurationMs = ms,
            DbPath = dbPath,
            ProcessInstanceId = ctx.ProcessInstanceId,
            Failures = failures,
            Traces = traces?.ToList() ?? [],
            SceneBefore = sceneBefore,
            SceneAfter = sceneAfter,
            LogLines = logLines.ToList(),
            WorkbenchHint = keep && !string.IsNullOrWhiteSpace(ctx.ProcessInstanceId)
                ? FormatWorkbenchHint(dbPath, ctx.ProcessInstanceId!)
                : null
        };
    }

    public static string FormatWorkbenchHint(string dbPath, string processInstanceId)
        => $"workbench/sql: db={dbPath}; processInstanceId={processInstanceId}（--keep 保留；可用 SQL 或调试工作台按实例排查）";

    static string? FirstNonEmpty(params string?[] values)
        => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
}
