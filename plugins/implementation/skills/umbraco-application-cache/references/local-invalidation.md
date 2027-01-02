# Local invalidation

A cached value needs an owner and a freshness rule. "Clear everything on every publish" is simple,
but it can erase useful cache constantly and still be wrong if the source is external data rather
than Umbraco content.

## Contents

- [Match invalidation to the source](#match-invalidation-to-the-source)
- [Local publish invalidation](#local-publish-invalidation)
- [When local is not enough](#when-local-is-not-enough)

## Building blocks (fetch the docs before implementing)

- **Recommended insertion/retrieval behavior**: [Getting/Adding/Updating/Inserting Into Cache](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/cache/updating-cache.md)
- **Publish-based example**: [Working with Caching](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/cache/examples/tags.md)
- **Notification handler registration and lifetime rules**: use `umbraco-notifications`
- **Service registration and lifetimes**: use `umbraco-services`

## Match invalidation to the source

Choose the narrowest correct rule:

- **Time-based external data**: a short expiration may be enough; no publish handler can know when
  the supplier changed.
- **Umbraco content-derived data**: invalidate when the relevant content/type/branch changes, not
  when any unrelated page is published.
- **Package-owned data**: expose an explicit invalidation path owned by the package and wire it to
  the package's change events.
- **Tunable but rarely changing data**: long-lived cache plus a deliberate administrative refresh
  can be better than guessing.

Keep unrelated cached values intact. Clearing an entire runtime cache or an entire subsystem because
one label changed is cache churn, not correctness.

## Local publish invalidation

A local handler can clear one exact key or key family. Use `Clear(key)` for one exact entry; `ClearByKey(prefix)` is a starts-with family clear, not an exact-key API:

```csharp
public class TopicLabelInvalidationHandler : INotificationHandler<ContentPublishedNotification>
{
    private readonly IAppPolicyCache _runtimeCache;

    public TopicLabelInvalidationHandler(AppCaches appCaches)
        => _runtimeCache = appCaches.RuntimeCache;

    public void Handle(ContentPublishedNotification notification)
    {
        foreach (var entity in notification.PublishedEntities)
        {
            if (entity.ContentType.Alias == "article")
            {
                _runtimeCache.Clear($"topic-label:{entity.Key}");
            }
        }
    }
}
```

This shape is appropriate only when one server owns all reads or when the cached value is produced
independently but can be regenerated on each server. Handle every relevant entity in a batch; do not
return after the first unsupported or unrelated item.

Register handlers using the pattern already used by the project. `umbraco-notifications` owns the
before/after notification choice, cancellation semantics and registration details.

## When local is not enough

`ContentPublishedNotification` runs on the server that performed the publish. On a load-balanced
site, another server can retain its own copy. Use `umbraco-distributed-cache` when the correctness
requirement is "all servers forget/update this value".

Also separate two ideas:

1. **Umbraco distributed invalidation** tells each node to invalidate its own cache.
2. **A shared cache store** stores the value outside the node so nodes read the same value.

They solve different problems. Redis is not a prerequisite for correct invalidation, and shared
storage does not automatically make local memory copies coherent.

## Done

Tell the user which exact entries are invalidated, what still uses time-based staleness, whether the
solution is single-node only, and what evidence was verified in a build or test.
