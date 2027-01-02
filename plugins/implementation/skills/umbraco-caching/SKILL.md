---
name: umbraco-caching
description: >
  Choose the right Umbraco 17+ cache before changing code: values your C# keeps asking for,
  invalidation that must reach every server, published content that should be ready after a
  restart, or complete Razor/API responses the server can reuse. Use whenever someone says a page
  keeps calling the same API, data is old after publishing, different servers show different
  content, the first pages after deployment are slow, or cache headers did not stop rendering
  work. Also use when reviewing a caching proposal before implementing it.
  SKIP: non-Umbraco projects, Umbraco before 17, partial-view caching and template rendering
  details (umbraco-templating), member access rules (umbraco-security), and a frontend-only cache
  such as Next.js revalidation with no Umbraco server change.
---

# Umbraco caching

Caching has several layers that solve different problems. Pick the layer from the symptom first;
do not cache before checking what is actually slow or stale.

| Symptom or goal | Owner | Use it for |
|---|---|---|
| The same C# code asks a service, database or content lookup for the same answer repeatedly | `umbraco-application-cache` | Values inside your application, key design, runtime/request lifetime, bounded staleness and local invalidation |
| One server forgets a cached value but another keeps showing the old answer | `umbraco-distributed-cache` | Umbraco cache refreshers and distributed invalidation messages across nodes |
| The first request after a restart or deployment waits for important published content | `umbraco-cache-seeding` | Seeding selected published documents/media into Umbraco's published caches at startup |
| Public Razor pages or Delivery API responses repeat the whole rendering work | `umbraco-output-caching` | Opt-in server output caching, eviction, variation and browser/proxy cache headers |

### How to decide

Ask only when the symptom does not answer it: **"Is it a value in your code, keeping it right
across servers, or complete pages/API responses?"** Treat "slow only on the first hit after a
restart" as a possible seeding problem even if the user calls it page caching.

A request can need more than one leaf. Example: a page can use output caching while an external
lookup inside it uses application caching, and a load-balanced site may also need distributed
invalidation. Route each implementation decision to its owner rather than merging the guidance.

## Boundaries

- Diagnose before caching. A slow query, over-querying template or unperformant value converter
  remains slow for the first uncached request; `umbraco-common-pitfalls` covers those checks.
- Static assets, browser caching and `[ResponseCache]` are part of `umbraco-output-caching`, not a
  separate response-caching implementation.
- Partial-view caching belongs with `umbraco-templating`; member authorization and privacy rules
  belong with `umbraco-security`.
- Redis or another shared store is a deployment choice, not the default answer to every stale
  cache. Umbraco's distributed invalidation messages and a shared value store are different things.
- Do not copy settings from latest-minor documentation into an older project. Verify keys and APIs
  against the installed Umbraco version before writing them.

## Version compatibility

Targets **Umbraco 17+**. Start from the official
[Cache & Distributed Cache](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/cache.md)
overview, then verify keys and APIs against the installed minor. Current `17.latest` documentation
may mention newer minor-version cache settings; leaf references call out the 17.5.x boundary where
relevant.

## Validation

Objective assertions live in [`evals/evals.json`](evals/evals.json); run them with
`umbraco-skill-evaluator`.

Coverage tier: **Documented**. This skill ships routing guidance only, no production assets.
