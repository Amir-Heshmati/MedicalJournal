using MedicalJournal.Application.Publishing.Editorial;

namespace MedicalJournal.Web.BackgroundServices;

public sealed class ScheduledPublicationWorker(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<ScheduledPublicationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5), clock);
        try
        {
            do
            {
                try { await PublishDueAsync(stoppingToken); }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "Could not load due publications. The next check will retry.");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    private async Task PublishDueAsync(CancellationToken ct)
    {
        await using var queryScope = scopes.CreateAsyncScope();
        var due = await queryScope.ServiceProvider.GetRequiredService<IEditorialWorkflow>().DueSchedulesAsync(ct);
        foreach (var target in due)
        {
            await using var scope = scopes.CreateAsyncScope();
            try
            {
                await scope.ServiceProvider.GetRequiredService<IEditorialWorkflow>().PublishDueAsync(target, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Could not publish scheduled {Kind} {Id}. The next check will retry.",
                    target.Kind, target.Id);
            }
        }
    }
}
