---
name: umbraco-cache-seeding
description: >
  Warm selected published Umbraco 17+ documents and media into the published caches at startup so
  important pages do not pay the first-load delay after a restart. Use when the first visitor after
  deployment waits longer, only the home page or priority sections should be ready early, warming
  the whole tree made startup worse, or editors expect newly created pages to join a warm-up set.
  Covers built-in breadth-first/content-type seed settings and custom document/media seed key
  providers. SKIP: whole rendered-page reuse (umbraco-output-caching), arbitrary application values
  (umbraco-application-cache), HTTP crawlers, non-Umbraco projects and Umbraco before 17.
---

# Cache seeding

Umbraco normally loads published content into cache lazily. Seeding selects document/media keys to
load into the published caches during startup. It does **not** cache rendered HTML or crawl URLs.

| Need | Reference |
|---|---|
| Use built-in selection/settings | [default-seeding.md](references/default-seeding.md) |
| Implement a custom seed key provider | [custom-seed-keys.md](references/custom-seed-keys.md) |

**Before writing code or configuration, open the matching reference and verify the installed
version's settings.** Some cache settings in current `17.latest` docs are newer than 17.5.3.

## Key facts

- Prefer built-in breadth-first or content-type seed selection when it fits.
- Custom providers return document or media keys; all providers are unioned and duplicates are not
  a concern.
- Seed keys are calculated and cached at startup. Content created later is not added to that
  original provider result until restart. Do not overstate the consequence: seed membership affects
  startup warming, seed-entry lifetime and reseeding after a full cache clear; it does not by itself
  prove that a newly published item can never enter the published cache before restart.
- Seeding has a startup cost. Keep the set small and intentional; do not seed an entire large tree
  to solve a problem caused by one slow uncached query.

## Version compatibility

Targets **Umbraco 17+**. Verify seed-key APIs against the exact minor installed in the user's
project. `MaximumLocalCacheItems`, the bounded L0 cache package, cache-size reporting and related
newer cache controls are **17.6+** concerns and are not part of a 17.5.x solution.

## Validation

Objective assertions live in [`evals/evals.json`](evals/evals.json); run them with
`umbraco-skill-evaluator`.

Coverage tier: **Documented**. The skill ships no production assets and does not claim a running
startup measurement.

The C# snippets in the references are uncompiled excerpts for orientation. Eval builds cover only
code generated in those runs, not these snippets themselves.
