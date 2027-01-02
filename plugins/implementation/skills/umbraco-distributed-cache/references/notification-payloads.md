# Notification payloads

Umbraco raises cache-refresher notifications after a cache refresh message is processed. These are
useful for reacting to cache state on a server, but they are not the same as management-service
`ContentPublishedNotification` events.

## Contents

- [Management events versus cache notifications](#management-events-versus-cache-notifications)
- [Read content payloads defensively](#read-content-payloads-defensively)
- [Flags, branches and batches](#flags-branches-and-batches)

## Building blocks (fetch the docs before implementing)

- **Notification types**: [Cache Refresher Notifications](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/notifications/cacherefresher-notifications.md)
- **General notification handling**: use `umbraco-notifications`
- **Distributed invalidation flow**: [refreshers-and-messaging.md](refreshers-and-messaging.md)

## Management events versus cache notifications

`ContentPublishedNotification` is a management event on the server that published. A
`ContentCacheRefresherNotification` is raised as part of cache refresh processing on a server. On
load-balanced sites, use the latter when work depends on that server's published cache having
caught up; use the former only for work tied to the publishing action itself.

Do not suppress Umbraco's own cache refreshers or rebuild its indexes to implement business cache
invalidation. Observe or dispatch the appropriate path.

## Read content payloads defensively

For content, the notification's `MessageObject` can be a payload array when
`MessageType` is `RefreshByPayload`/JSON-equivalent. A 17.5.3 `ContentCacheRefresher.JsonPayload`
contains:

- `Id` (`int`);
- `Key` (`Guid?`);
- `ChangeTypes` (`TreeChangeTypes` flags);
- `Blueprint` (`bool`);
- `PublishedCultures` and `UnpublishedCultures` (`string[]?`).

Payload shape varies by `MessageType` and refresher. Handle unknown shapes by ignoring or logging
them without throwing, and treat full refreshes as a separate case rather than pretending they are
one item.

## Flags, branches and batches

`TreeChangeTypes` is a flags enum. Use flag-aware tests such as:

```csharp
var isNodeRefresh = payload.ChangeTypes.HasFlag(TreeChangeTypes.RefreshNode);
var isBranchRefresh = payload.ChangeTypes.HasFlag(TreeChangeTypes.RefreshBranch);
var isRemoval = payload.ChangeTypes.HasFlag(TreeChangeTypes.Remove);
var isRefreshAll = payload.ChangeTypes.HasFlag(TreeChangeTypes.RefreshAll);
```

Do not compare the whole value with `== TreeChangeTypes.RefreshNode`: combined flags are valid.
Likewise, do not return from a loop when the first item is unsupported, missing a key, a blueprint,
or unrelated. Continue to later valid items.

Check `RefreshAll` before requiring a key. A full content refresh can be represented as a payload
whose `ChangeTypes` contains `TreeChangeTypes.RefreshAll` and whose `Key` is null. If the loop first
skips every keyless payload, it silently discards the full-refresh case while appearing to handle it
later.

A branch refresh means the root and everything under it may be affected. If you cannot expand the
branch precisely, invalidate the owned entries for that branch rather than only the root. Removal
must not be treated as a publish for outbound synchronization or personalized recomputation.

## Done

Tell the user which notification runs where, which payload shapes are supported, how combined flags
and mixed batches are handled, and what a full refresh does.
