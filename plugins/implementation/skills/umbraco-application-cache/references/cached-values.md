# Cached values

Cache a value only after identifying the repeated work, the inputs that change the answer, and the
staleness the feature can tolerate. Caching does not fix an inefficient query; it only repeats its
result less often.

## Contents

- [Building blocks](#building-blocks-fetch-the-docs-before-implementing): read first for the official pages to fetch
- [Choose the cache](#choose-the-cache): read when choosing runtime, request, or isolated cache
- [Design the key](#design-the-key): read before writing any key that includes site, language, user, or tenant data
- [Choose lifetime and value shape](#choose-lifetime-and-value-shape): read when deciding expiration, staleness, and cached object shape
- [Implementation pattern](#implementation-pattern): read when writing constructor injection and get-or-add code

## Building blocks (fetch the docs before implementing)

- **Cache overview and cautions**: [Cache & Distributed Cache](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/cache.md)
- **Cache types and constructor injection**: [Accessing the Cache](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/cache/application-cache.md)
- **Get/add/update APIs**: [Getting/Adding/Updating/Inserting Into Cache](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/cache/updating-cache.md)
- **End-to-end tag example**: [Working with Caching](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/cache/examples/tags.md)

The tags example is about caching Umbraco content tag data. Do not infer a general-purpose tag API
on `AppCaches` from it.

## Choose the cache

Inject `Umbraco.Cms.Core.Cache.AppCaches`; do not new up or access static cache state:

```csharp
public class CatalogueCards
{
    private readonly IAppPolicyCache _runtimeCache;
    private readonly IAppCache _requestCache;

    public CatalogueCards(AppCaches appCaches)
    {
        _runtimeCache = appCaches.RuntimeCache;
        _requestCache = appCaches.RequestCache;
    }
}
```

Choose deliberately:

| Cache | Lifetime | Good for | Avoid for |
|---|---|---|---|
| `RuntimeCache` | Across requests until expiry, explicit clear, memory pressure/restart | Shared reference data and expensive repeatable lookups | Per-user/per-request answers without a user dimension in the key |
| `RequestCache` | Current request only | Reusing the same answer several times while rendering one request | Anything that must survive to the next visit |
| `IsolatedCaches` | Owned subsystem cache family | Package/repository families that need controlled clearing | General business data with no ownership boundary |

## Design the key

A cache key is a contract. Include every input that can change the returned value:

- content/entity identifier and operation;
- site, tenant, domain or branch;
- culture/language and segment when the output varies;
- category, page, sort, query or selection;
- member/user/group only when the value is genuinely personalized.

Never put personalized data under a public key. Conversely, do not include irrelevant request data
such as tracking cookies: that fragments the cache without improving correctness.

Use an unambiguous key format. `catalogue-cards:{siteKey}:{culture}:{category}:{count}` is easier
to inspect than concatenated raw values with no separators. Document which subsystem owns each
prefix and who is allowed to invalidate it.

## Choose lifetime and value shape

- Prefer a bounded expiration when the source can change outside Umbraco or when missing one change
  is worse than a short delay.
- Do not cache forever merely because restart currently hides the problem. Pair long lifetimes with
  explicit invalidation.
- Store immutable or effectively stable DTOs. Avoid `HttpContext`, scoped services, lazy objects,
  open connections, and published objects that are valid only for the current request or cache
  generation.
- Keep entries small enough that turnover does not create memory pressure. If a huge tree scan is
  the real problem, fix the query first and consider `umbraco-common-pitfalls`.

## Implementation pattern

Use a strongly typed get-or-add callback and pass a timeout where bounded staleness is intended:

```csharp
var cards = _runtimeCache.GetCacheItem(
    $"catalogue-cards:{siteKey}:{culture}:{category}:{count}",
    () => _supplierCatalog.GetCards(siteKey, culture, category, count),
    TimeSpan.FromMinutes(5));
```

For request-only reuse use the same pattern on `_requestCache`, normally without a cross-request
expiration. Use `GetCacheItem<T>(key)` without a callback only when a missing entry is valid, and
`InsertCacheItem` when replacing is intentional rather than incidental.

Compile-check overloads against the installed package. The exact overload set and nullability are
versioned API, not something to reproduce from memory.

## Done

Tell the user which cache lifetime was chosen, exactly which dimensions are in the key, how stale
the answer may become, and what event or expiry makes it fresh again.
