namespace Acme.PartnerSync;

public sealed class PartnerSyncWorker(ILogger<PartnerSyncWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // TODO: read every partnerResource page from the Umbraco Delivery API and push it to search.
        logger.LogInformation("Partner sync is not implemented yet.");
        return Task.CompletedTask;
    }
}
