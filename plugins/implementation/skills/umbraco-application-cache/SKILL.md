---
name: umbraco-application-cache
description: >
  Cache expensive values in Umbraco 17+ C# with AppCaches: repeated external API, database or
  content lookups, runtime versus request lifetime, cache keys that must not mix sites, languages,
  users or tenants, expiration, and local invalidation when the source changes. Use whenever a page
  keeps asking for the same data, a helper should remember an answer only for this visit, labels or
  summaries stay old until restart, or code uses static dictionaries/HttpRuntime.Cache directly.
  SKIP: whole Razor/API responses (umbraco-output-caching), startup warming of published content
  (umbraco-cache-seeding), invalidation across several servers (umbraco-distributed-cache),
  non-Umbraco projects and Umbraco before 17.
---

# Application cache

Use `AppCaches` for values produced inside your C# code. Do not use `HttpRuntime.Cache`,
`HttpContext.Current.Cache`, static dictionaries, or a random singleton as a substitute.

| Need | Reference |
|---|---|
| Choose the cache and design safe keys/lifetimes | [cached-values.md](references/cached-values.md) |
| Make a cached value change when its source changes | [local-invalidation.md](references/local-invalidation.md) |

**Before writing code, open the matching reference.** The key/lifetime and invalidation mistakes it
covers are the ones that leak data or make a site look randomly stale.

## Decision rules

- Use **request cache** when the value may be reused only within the current HTTP request and must
  be fresh on the next request.
- Use **runtime cache** when the value may survive across requests, with an expiration or explicit
  invalidation that matches the source.
- Use an **isolated cache** when a subsystem owns a family of entries and must clear or manage it
  without scanning unrelated runtime-cache keys.
- Cache stable DTOs/values, not scoped services, request state, or objects whose lifetime is bound
  to the published-content request.
- If more than one Umbraco node must forget the value, local invalidation is not enough: use
  `umbraco-distributed-cache`.

## Version compatibility

Targets **Umbraco 17+**. Fetch the versioned documentation and verify APIs against the exact minor installed in the user's project; 17.latest can include newer settings than 17.5.x.

## Validation

Objective assertions live in [`evals/evals.json`](evals/evals.json); run them with
`umbraco-skill-evaluator`.

Coverage tier: **Documented**. The skill ships no production assets; its eval fixtures are inputs
for generated implementations, not runtime proof.

The C# snippets in the references are uncompiled excerpts for orientation. Eval builds cover only
code generated in those runs, not these snippets themselves.
