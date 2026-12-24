using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using sailflow.hosting;
using sailflow.service;

namespace SleveenAdmin.Sailflow.Timeout;

/// <summary>
/// §A Host 作业：AutoApprove 锚点代办 / 自动拒绝 / 超时扫描（提醒走 TaskNotifier）。
/// 策略跳过主路径：Outbox Kind=AssigneeAutoApprove；遗留无锚点的 skip 待办仍兜底扫一次。
/// </summary>
public sealed class SailNodePolicyJobWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<SailNodePolicyJobWorker> logger) : BackgroundService
{
    const int DefaultIntervalSeconds = 30;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSec = configuration.GetValue("Sail:NodePolicy:JobIntervalSeconds", DefaultIntervalSeconds);
        if (intervalSec < 5)
            intervalSec = 5;
        var interval = TimeSpan.FromSeconds(intervalSec);
        var maxAttempts = configuration.GetValue("Sail:NodePolicy:TimeoutMaxAttempts", SailNodePolicyJobRunner.DefaultMaxAttempts);
        if (maxAttempts < 1)
            maxAttempts = SailNodePolicyJobRunner.DefaultMaxAttempts;

        logger.LogInformation(
            "Sail NodePolicy job worker started (interval={Interval}s, timeoutMaxAttempts={Max})",
            intervalSec, maxAttempts);

        // 启动先等一轮，避免与冷启动/首发 StartProcess 抢 SQLite 写锁
        try
        {
            await Task.Delay(interval, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        var runner = new SailNodePolicyJobRunner(logger);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var sail = scope.ServiceProvider.GetRequiredService<SailClient>();
                var wf = scope.ServiceProvider.GetRequiredService<IWorkflowService>();
                runner.Tick(sail, wf, maxAttempts, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "NodePolicy job tick failed");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
