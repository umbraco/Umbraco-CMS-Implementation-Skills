# Refreshers and messaging

Use a cache refresher when data cached in application memory must be invalidated consistently on
every Umbraco node. The refresher performs the local work; `DistributedCache` queues the message;
Umbraco's server messaging delivers it according to the configured topology.

## Contents

- [Building blocks](#building-blocks-fetch-the-docs-before-implementing): read first for the official pages to fetch
- [Choose the invalidation contract](#choose-the-invalidation-contract): read before choosing ids, JSON, payloads, or RefreshAll
- [Implement and register a refresher](#implement-and-register-a-refresher): read when writing or registering a custom refresher
- [Dispatch invalidation](#dispatch-invalidation): read when deciding which DistributedCache method to call
- [Topology and Redis](#topology-and-redis): read when the question concerns load balancing, messaging, or Redis

## Building blocks (fetch the docs before implementing)

- **Distributed-cache concepts**: [Cache & Distributed Cache](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/cache.md)
- **Refresher concepts**: [ICacheRefresher](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/cache/icacherefresher.md)
- **Messenger responsibility**: [IServerMessenger](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/cache/iservermessenger.md)

The overview links to old v9 core examples. Treat those as background only; resolve signatures
against the installed v17 package/source.

## Choose the invalidation contract

Use the smallest payload that identifies what changed:

- integer or GUID id when one entry is enough;
- `ICacheRefresher<T>` when callers already have strongly typed instances;
- `IJsonCacheRefresher` or `IPayloadCacheRefresher<TPayload>` when removal/refresh mode, branch
  shape, cultures or other dimensions cannot fit one id;
- `RefreshAll` only when the whole family is genuinely invalid.

`Refresh` and `Remove` may both mean "drop the cached value so it is re-read" for a memory cache,
but keep the semantic distinction when one can update in place and the other must delete.

## Implement and register a refresher

Prefer `PayloadCacheRefresherBase<TNotification, TPayload>` for a custom payload refresher. The base
class deserializes with Umbraco's `IJsonSerializer` and publishes cache-refresher notifications.
Implementing `IPayloadCacheRefresher<T>` directly is valid, but easier to get wrong: Umbraco writes
payload JSON with camel-case property names, which default `System.Text.Json` options will not bind
to Pascal-case C# properties, and a direct implementation does not publish the standard notifications.

Confirm the exact signatures in the installed Umbraco minor before adapting this shape:

```csharp
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Sync;

public sealed class DirectoryChangePayload
{
    public int Id { get; set; }
    public Guid Key { get; set; }
    public bool Removed { get; set; }
}

public sealed class DirectoryCacheRefresherNotification : CacheRefresherNotification
{
    public DirectoryCacheRefresherNotification(object messageObject, MessageType messageType)
        : base(messageObject, messageType)
    {
    }
}

public sealed class DirectoryCacheRefresher
    : PayloadCacheRefresherBase<DirectoryCacheRefresherNotification, DirectoryChangePayload>
{
    public static readonly Guid UniqueId = new("PUT-A-STABLE-UNIQUE-GUID-HERE");

    public DirectoryCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IEventAggregator eventAggregator,
        ICacheRefresherNotificationFactory factory)
        : base(appCaches, serializer, eventAggregator, factory)
    {
    }

    public override Guid RefresherUniqueId => UniqueId;
    public override string Name => "Directory cache refresher";

    public override void RefreshAll()
    {
        AppCaches.RuntimeCache.ClearByKey("directory:");
        base.RefreshAll();
    }

    public override void Refresh(int id)
    {
        AppCaches.RuntimeCache.Clear($"directory:id:{id}");
        base.Refresh(id);
    }

    public override void Remove(int id)
    {
        AppCaches.RuntimeCache.Clear($"directory:id:{id}");
        base.Remove(id);
    }

    public override void Refresh(Guid key)
    {
        AppCaches.RuntimeCache.Clear($"directory:key:{key}");
        base.Refresh(key);
    }

    public override void Refresh(DirectoryChangePayload[] payloads)
    {
        foreach (var payload in payloads)
        {
            if (payload is null)
            {
                continue;
            }

            // Refresh and remove both mean "forget the cached answer" for this memory cache.
            // Clear every stable identifier supplied; later valid entries must still run when one
            // entry is malformed.
            if (payload.Id > 0)
            {
                AppCaches.RuntimeCache.Clear($"directory:id:{payload.Id}");
            }

            if (payload.Key != Guid.Empty)
            {
                AppCaches.RuntimeCache.Clear($"directory:key:{payload.Key}");
            }
        }

        base.Refresh(payloads);
    }

    // RefreshInternal is not overridden: this refresher owns no isolated repository cache. The base
    // payload implementation is a no-op, while Refresh above performs the application-cache eviction
    // and publishes the notification.
}
```

Generate one stable GUID for the refresher and never change it after deployment; instructions and
registration depend on it. Register it where the project registers Umbraco services:

```csharp
builder.CacheRefreshers().Add<DirectoryCacheRefresher>();
```

`ClearByKey(prefix)` clears every key starting with the prefix. Use it for the deliberately named family in `RefreshAll`, never as a substitute for exact-key `Clear(key)`: `directory:id:1` must not also remove `directory:id:10`. Process every item in a batch. Unknown or malformed entries should be skipped individually after
being recorded; they must not prevent later valid entries from being invalidated.

## Dispatch invalidation

Inject `Umbraco.Cms.Core.Cache.DistributedCache` at the point where the source changes and dispatch
the refresher by its stable id:

```csharp
_distributedCache.RefreshByPayload(
    DirectoryCacheRefresher.UniqueId,
    new[] { new DirectoryChangePayload { Id = entry.Id, Key = entry.Key, Removed = false } });
```

Other dispatch forms include `Refresh(guid, int/Guid)`, `Remove(...)`, and `RefreshAll(guid)`.
Use the form matching the implemented contract. Dispatch after the change is accepted, not before a
vetoable operation has succeeded.

## Topology and Redis

In a single-server deployment the local refresher still runs. In a load-balanced deployment Umbraco
messaging arranges for other servers to receive instructions. This is independent of whether cached
values are stored in local memory or an external store.

Redis may be appropriate as a shared output/value store for a specific deployment, but it is not a
required substitute for a refresher. If each server keeps a local memory copy, a shared Redis entry
does not invalidate that copy. State what was proven: a unit/fake bus proves dispatch logic only;
it does not prove database instruction delivery, server roles, timing, or cluster convergence.

## Done

Tell the user the stable refresher id, payload shape, registration point, dispatch point, batch
behavior, and which parts were not verified against a real multi-node environment.
