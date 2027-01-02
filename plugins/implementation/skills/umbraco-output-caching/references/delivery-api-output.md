# Delivery API output caching

Use this for Content/Media Delivery API responses in a headless architecture. Do not use it for
Razor pages; those belong in [website-output.md](website-output.md).

## Contents

- [Building blocks](#building-blocks-fetch-the-docs-before-implementing)
- [Enable and understand defaults](#enable-and-understand-defaults)
- [Variation, access and personalization](#variation-access-and-personalization)
- [Eviction, new items and topology](#eviction-new-items-and-topology)

## Building blocks (fetch the docs before implementing)

- **Complete Delivery API output-cache guide**: [Output Caching](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api/output-caching.md)
- **Delivery API entry point and neighboring concerns**: use `umbraco-content-delivery-api`
- **ASP.NET Core middleware concepts**: [Output caching middleware](https://learn.microsoft.com/en-us/aspnet/core/performance/caching/output)

## Enable and understand defaults

The documented configuration is under `Umbraco:CMS:DeliveryApi:OutputCache`:

- `Enabled` default `false`;
- `ContentDuration` default one minute in Umbraco 17.5.3;
- `MediaDuration` default one minute in Umbraco 17.5.3.

Docs correction: the 17.latest output-caching page currently says both durations default to 10
seconds. The 17.5.3 `DeliveryApiSettings.OutputCacheSettings` source defaults both to one minute;
check the installed version before repeating the table.

Output caching is server-side reuse of API responses. It does not replace a frontend CDN/cache, and
a frontend cache does not replace this server layer.

## Security gate

Before enabling output caching for a protected site, check the installed CMS version against
[GHSA-25pj-q9w9-69px](https://github.com/umbraco/Umbraco-CMS/security/advisories/GHSA-25pj-q9w9-69px)
and the current [Umbraco security advisories](https://github.com/umbraco/Umbraco-CMS/security/advisories).
That advisory affects Umbraco 17.0.0-17.8.2, including 17.5.3, when output caching is enabled for
protected media, Delivery API member authorization, or Basic Auth. Upgrade to 17.8.3 or later
before enabling those configurations; otherwise disable output caching or use the advisory's
short-duration workarounds. Do not treat the default preview/public-access exclusions as a
complete security boundary on an affected version, and recheck the advisory because fixes change.

Preview requests and requests without public access are excluded by default. Keep those exclusions
unless there is a specific reviewed reason and implementation.

## Variation, access and personalization

By default, content responses vary by `Accept-Language`, `Accept-Segment`, and `Start-Item` headers;
media responses vary by `Start-Item`. Add `IDeliveryApiOutputCacheVaryByProvider` only for additional
request dimensions that truly change output.

Do not cache personalized API output as one public entry. If member-specific output is required,
first use `umbraco-delivery-api-protected-content`/`umbraco-security` boundaries to establish the
access model; output caching may be inappropriate or need explicit safe variation.

Documented extension points include:

- `IDeliveryApiOutputCacheRequestFilter` — request/content-aware cacheability; replace the single
  default with `AddUnique`.
- `IDeliveryApiOutputCacheTagProvider` / `IDeliveryApiOutputCacheEvictionProvider` — additive custom
  dependency tags and eviction tags registered as singletons.
- `IDeliveryApiOutputCacheManager` — programmatic content/media/tag/all eviction.
- `IDeliveryApiOutputCacheVaryByProvider` — additional vary-by rules registered additively as
  singletons.

The Delivery API assemblies are not necessarily referenced merely because website assemblies are.
Verify the project references and compile against its installed Umbraco packages before writing the
implementation.

## Eviction, new items and topology

Cached content responses are tagged by their own key, ancestors, content type and relation-derived
information as documented; media responses are tagged by media key. Publishing evicts cached
responses that already contain the changed item through those tags. The content-type tag is not
automatically evicted for every publish of an item of that type; it is a target for programmatic or
custom eviction. A listing response cannot automatically depend on an item that did not exist when
it was cached: publishing a brand-new item does not by itself evict a listing that never contained
it, so the item can remain absent until the listing entry expires or explicit eviction/dependency
logic runs. Keep listing durations short where freshness matters or implement explicit eviction
only when the semantics are clear.

Branch operations, relation changes, content type changes and external data each need explicit test
cases. Do not infer full coverage from one single-item publish test.

As with website output caching, the default store is per-instance memory and a shared Redis store is
a deliberate topology choice. Umbraco invalidation messages and shared response storage solve
different parts of the problem.

## Prove behavior honestly

Use observable API execution/response behavior, not only an `Age` header. Report separate results
for a repeated hit, preview/non-public request, language/segment/start-item variant, existing item
update, new item in a listing, media response, and relation/branch case. Label fake or single-process
tests as such; they do not prove load-balanced invalidation.

## Done

Tell the user the cache layer changed, durations, variation dimensions, access exclusions, listing
limitations, topology assumptions, and exactly what was verified.
