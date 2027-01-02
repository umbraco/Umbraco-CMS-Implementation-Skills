using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services.Changes;

namespace Acme.CachingEval;

// Intentionally problematic starting point: correct only when every read happens on the publishing server.
public sealed class LocalOnlySummaryInvalidationHandler : INotificationHandler<ContentPublishedNotification>
{
    private readonly ICardSummaryLocalCache _localCache;

    public LocalOnlySummaryInvalidationHandler(ICardSummaryLocalCache localCache)
        => _localCache = localCache;

    public void Handle(ContentPublishedNotification notification)
    {
        foreach (var entity in notification.PublishedEntities)
        {
            if (entity.ContentType.Alias == "article")
            {
                _localCache.Clear(entity.Key);
            }
        }
    }
}

// Intentionally problematic starting point: equality misses combined flags and return drops later batch entries.
public sealed class BatchCardInvalidationHandler : INotificationHandler<ContentCacheRefresherNotification>
{
    private readonly ICardSummaryLocalCache _localCache;

    public BatchCardInvalidationHandler(ICardSummaryLocalCache localCache)
        => _localCache = localCache;

    public void Handle(ContentCacheRefresherNotification notification)
    {
        if (notification.MessageObject is not ContentCacheRefresher.JsonPayload[] payloads)
        {
            return;
        }

        foreach (var payload in payloads)
        {
            if (payload.Key is null)
            {
                return;
            }

            if (payload.ChangeTypes == TreeChangeTypes.RefreshNode)
            {
                _localCache.Clear(payload.Key.Value);
            }
        }
    }
}
