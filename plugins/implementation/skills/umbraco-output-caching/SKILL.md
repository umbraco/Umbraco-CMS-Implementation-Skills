---
name: umbraco-output-caching
description: >
  Reuse complete Umbraco 17+ Razor page or Content Delivery API responses safely with opt-in
  server-side output caching, while preserving preview, signed-in member privacy, language/query
  variation, publish eviction and multi-server behavior. Use when cache headers did not stop Razor
  or API work on every request, public pages should be faster without leaking another member's
  name, listings miss new articles, or a headless site asks whether Umbraco API responses can be
  reused. Includes response caching for Cache-Control/static assets/ImageSharp.
  SKIP: arbitrary C# values (umbraco-application-cache), published-content startup warming
  (umbraco-cache-seeding), frontend-only framework caches, non-Umbraco projects and Umbraco before 17.
---

# Output and response caching

Server output caching and response headers are different layers:

- **Output caching** stores a rendered response on the server so Razor/API work is not re-executed.
- **Response caching** writes HTTP cache headers so browsers/proxies can reuse a response; the
  server still handles requests that reach it.

| Need | Reference |
|---|---|
| Razor-rendered website pages | [website-output.md](references/website-output.md) |
| Content/Media Delivery API responses | [delivery-api-output.md](references/delivery-api-output.md) |
| Browser/proxy headers, static files and ImageSharp | [response-caching.md](references/response-caching.md) |

**Before writing configuration or code, open the correct reference.** Do not use the Delivery API
setup for a Razor page, or website page guidance for a headless API response.

## Safety rules

- Output caching is opt-in and disabled by default. Keep preview requests uncached.
- Output caching does not reduce the first uncached render or fix an expensive template/query; check
  first-hit rendering cost separately instead of using the cache to hide it.
- Do not cache authenticated/member-specific output by default. If personalization is server-side,
  output caching may be the wrong tool unless variation and privacy are explicitly designed.
- Vary by every request dimension that changes the response, such as culture, query, or a deliberate
  header. Do not vary by irrelevant cookies/headers.
- Publishing eviction depends on tags. Check changed items, ancestors/branches, relationships and
  new items in listings rather than assuming one content key covers everything.
- Per-instance output memory plus invalidation is not the same as a shared Redis output store. Redis
  is an explicit topology choice.
- Before enabling protected output caching, check the installed CMS version against the current
  Umbraco security advisories. Do not assume the default filters make member/API-key-protected
  content, protected media, or Basic Auth responses safe on every 17.x minor.

## Version compatibility

Targets **Umbraco 17+**, but the website output-caching feature and the aligned extension and
eviction APIs described here are 17.4+ concerns. On 17.0-17.3, verify which subset is available
before applying this guidance. Smaller package references may not include every assembly; verify
extension methods against the installed package and exact minor before implementing.

## Validation

Objective assertions live in [`evals/evals.json`](evals/evals.json); run them with
`umbraco-skill-evaluator`.

Coverage tier: **Documented**. The skill ships no production assets and does not claim live cache-hit
measurements.
