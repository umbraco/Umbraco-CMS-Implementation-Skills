using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Infrastructure;
using Umbraco.Cms.Infrastructure.Examine;
using Umbraco.Cms.Infrastructure.Models;

namespace Umbraco_CMS.Skills.Blank.FixtureSite;

/// <summary>
/// Keeps Examine indexing out of the way while the examples seed this host's content at startup, then
/// rebuilds the indexes once, synchronously, before the host serves anything that depends on them.
///
/// Why: every example seeds on <see cref="UmbracoApplicationStartedNotification"/>, and most of them
/// publish the whole tree from the root. Each publish queues a Delivery API index update on Umbraco's
/// background queue, and that update reads the tree back (ReindexDescendants, a paged read inside one
/// transaction) while the NEXT example's publish is writing it. Under SQLite with Cache=Shared (Umbraco's
/// default connection string), connections lock whole tables, so the open read and the open write block
/// each other. Both get SQLITE_LOCKED, Umbraco's retry policy treats that as transient, and neither
/// finishes. On a hosted runner about one boot in five deadlocked this way: the seeded content never
/// reached the index, and every database-backed request failed after SQLite's 30 s busy timeout.
///
/// Suspending indexing is what Umbraco itself does around bulk content writes such as package installs,
/// through the same <see cref="Suspendable.ExamineEvents"/> switch the indexing handlers check.
///
/// Ordering is guaranteed by how Umbraco publishes a notification: every synchronous handler runs
/// first, then the asynchronous handlers one at a time in registration order. The examples' seeders are
/// all asynchronous, so <see cref="SuspendIndexingForSeeding"/> (synchronous) runs before any of them,
/// and <see cref="ResumeIndexingAfterSeeding"/> runs after all of them because Program.cs registers it
/// after AddComposers(), which is where every example registers its seeder.
/// </summary>
public sealed class SuspendIndexingForSeeding : INotificationHandler<UmbracoApplicationStartedNotification>
{
    private readonly ILogger<SuspendIndexingForSeeding> _logger;

    public SuspendIndexingForSeeding(ILogger<SuspendIndexingForSeeding> logger) => _logger = logger;

    public void Handle(UmbracoApplicationStartedNotification notification) =>
        Suspendable.ExamineEvents.SuspendIndexers(_logger);
}

/// <summary>The second half of <see cref="SuspendIndexingForSeeding"/>; see there for why.</summary>
public sealed class ResumeIndexingAfterSeeding : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    private readonly IIndexRebuilder _indexRebuilder;

    public ResumeIndexingAfterSeeding(IIndexRebuilder indexRebuilder) => _indexRebuilder = indexRebuilder;

    public Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        // ResumeIndexers rebuilds every index if anything tried to index while suspended. Its own rebuild
        // runs on a background thread, which would put a full rebuild (each index emptied, then
        // repopulated) in parallel with the first tests. Hand it a rebuilder that runs synchronously
        // instead, so the indexes are complete before the host serves the queries that wait on them.
        Suspendable.ExamineEvents.ResumeIndexers(new SynchronousIndexRebuilder(_indexRebuilder));
        return Task.CompletedTask;
    }

    /// <summary>Forwards to Umbraco's rebuilder with the background thread switched off.</summary>
    private sealed class SynchronousIndexRebuilder : IIndexRebuilder
    {
        private readonly IIndexRebuilder _inner;

        public SynchronousIndexRebuilder(IIndexRebuilder inner) => _inner = inner;

        public bool CanRebuild(string indexName) => _inner.CanRebuild(indexName);

        public void RebuildIndex(string indexName, TimeSpan? delay = null, bool useBackgroundThread = true) =>
            _inner.RebuildIndexAsync(indexName, delay, useBackgroundThread: false).GetAwaiter().GetResult();

        public Task<Attempt<IndexRebuildResult>> RebuildIndexAsync(
            string indexName, TimeSpan? delay = null, bool useBackgroundThread = true) =>
            _inner.RebuildIndexAsync(indexName, delay, useBackgroundThread: false);

        public void RebuildIndexes(bool onlyEmptyIndexes, TimeSpan? delay = null, bool useBackgroundThread = true) =>
            _inner.RebuildIndexesAsync(onlyEmptyIndexes, delay, useBackgroundThread: false).GetAwaiter().GetResult();

        public Task<Attempt<IndexRebuildResult>> RebuildIndexesAsync(
            bool onlyEmptyIndexes, TimeSpan? delay = null, bool useBackgroundThread = true) =>
            _inner.RebuildIndexesAsync(onlyEmptyIndexes, delay, useBackgroundThread: false);

        public Task<bool> IsRebuildingAsync(string indexName) => _inner.IsRebuildingAsync(indexName);
    }
}
