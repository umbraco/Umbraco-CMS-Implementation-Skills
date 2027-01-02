# Website output caching

Use this for server-rendered Razor pages routed through the Umbraco website pipeline. It caches the
rendered HTML on the server; it is not merely a `Cache-Control` header.

## Contents

- [Building blocks](#building-blocks-fetch-the-docs-before-implementing)
- [Enable and scope it](#enable-and-scope-it)
- [Privacy and variation](#privacy-and-variation)
- [Eviction and listings](#eviction-and-listings)
- [Prove behavior honestly](#prove-behavior-honestly)

## Building blocks (fetch the docs before implementing)

- **Complete website output-cache guide**: [Website Output Caching](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/caching/website-output-caching.md)
- **Route-hijacking interaction**: [Custom MVC controllers](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/application-code/backend-and-custom-logic/routing/custom-controllers.md)
- **ASP.NET Core middleware concepts**: [Output caching middleware](https://learn.microsoft.com/en-us/aspnet/core/performance/caching/output)

## Enable and scope it

The documented configuration is under `Umbraco:CMS:Website:OutputCache`:

- `Enabled` default `false`;
- `ContentDuration` default 10 seconds.

Enable it deliberately. Even a short duration can collapse concurrent rendering work during a
traffic spike, but it is not a fix for a slow template. Diagnose expensive rendering first.

Before enabling it on a site using Basic Auth, check the installed CMS version against
[GHSA-25pj-q9w9-69px](https://github.com/umbraco/Umbraco-CMS/security/advisories/GHSA-25pj-q9w9-69px)
and the current [Umbraco security advisories](https://github.com/umbraco/Umbraco-CMS/security/advisories).
That advisory affects Umbraco 17.0.0-17.8.2, including 17.5.3, when website output caching and
Basic Auth are enabled. Upgrade to 17.8.3 or later, or disable/reduce output caching as the
advisory recommends. Do not assume the normal output-cache exclusions make protected responses
safe on every 17.x minor.

Standard Umbraco pages and controllers inheriting `RenderController` are in scope. Preview requests,
authenticated member requests, no-store responses, responses with cookies, explicit no-cache
requests, and direct `IRenderController` implementations are excluded by default. Verify these
details in the installed version before relying on them.

## Privacy and variation

Do not bypass the authenticated-member exclusion because a page is "mostly public". If a response
contains a member's name, permissions, cart, or other user-specific server-rendered content, a shared
entry can disclose it. Prefer client-side personalization, exclude the page, or design explicit safe
variation with a privacy review.

Use `IWebsiteOutputCacheVaryByProvider` for real response dimensions. When adapting docs examples,
add the required ASP.NET Core/Umbraco usings and compile against the installed version. Vary by
culture only when the request actually carries culture outside the URL/route key, and by selected
query keys such as `page` or `sort` when they alter output. Do not use every cookie or header as a
cache dimension.

Other documented extension points:

- `IWebsiteOutputCacheRequestFilter` — cacheability decisions; replace the single default with
  `AddUnique`.
- `IWebsiteOutputCacheDurationProvider` — per-content duration; replace the single default with
  `AddUnique`, return `null` for default and `TimeSpan.Zero` to disable that item.
- `IWebsiteOutputCacheVaryByProvider` — additional vary-by dimensions; register additively as a
  singleton.
- `IWebsiteOutputCacheTagProvider` / `IWebsiteOutputCacheEvictionProvider` — additive custom tag
  and eviction pairs registered as singletons.
- `IWebsiteOutputCacheManager` — programmatic eviction by content, tag, or all entries.

## Eviction and listings

Cached pages are tagged with their own key, ancestors, content type and relation-derived tags as
documented. This helps eviction when existing content changes. The content-type tag is a targeting
dimension for programmatic or custom eviction; an ordinary item publish does not automatically evict
every page tagged with that content type. It also does not mean every listing knows about an item
that did not exist when the listing was first cached. Test brand-new items separately from updates
to existing items, and choose duration/custom tags accordingly.

Branch operations, related pickers and external data need explicit thought. Use custom tag/eviction
pairs only when the default tags do not represent the dependency. Do not register broad eviction of
all pages for every publish as the first answer.

## Load-balanced output

The default output cache is per-instance memory. Distributed invalidation keeps entries coherent
when Umbraco knows what changed, but each instance still stores its own response copy. A shared
store such as Redis is a deployment trade-off for memory, cold starts, restart survival or large
clusters; it is not automatically required for two nodes.

## Prove behavior honestly

An `Age` header can be evidence, but it is not the only proof. Better evidence is an observable
render counter/timestamp or deliberately different response body behavior across repeated requests,
combined with publish/edit tests. Say exactly which cases were exercised: repeat hit, preview,
authenticated request, culture/query variant, existing-item update, new listing item, and branch or
relation change. Do not claim multi-node convergence without a multi-node environment.

## Done

Tell the user whether server output caching was appropriate, the exact duration/variation/privacy
choices, what publish eviction covers and does not cover, and which behavior was observed rather
than inferred.
