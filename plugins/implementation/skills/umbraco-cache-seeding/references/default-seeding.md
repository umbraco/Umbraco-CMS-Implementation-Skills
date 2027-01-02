# Default seeding

Start with built-in seed selection when the requirement is simple: a bounded number of broadly
important documents/media, or all items of a small number of document types.

## Contents

- [What seeding warms](#what-seeding-warms)
- [Built-in settings](#built-in-settings)
- [Choose a bounded strategy](#choose-a-bounded-strategy)

## Building blocks (fetch the docs before implementing)

- **Behavior and startup snapshot semantics**: [Cache Seeding](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/cache/cache-seeding.md)
- **Settings names and defaults**: [Cache settings](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/configuration/cache-settings.md)

## What seeding warms

Seeding warms Umbraco's published document/media caches (`IPublishedContentCache` and
`IPublishedMediaCache`). It reduces the first published-content load. It does not:

- render Razor templates;
- execute controllers or view components;
- warm external APIs;
- guarantee a complete page/API response is reused;
- replace an HTTP warm-up crawler if the goal is to exercise a full rendering pipeline.

For repeated rendered responses use `umbraco-output-caching`; for arbitrary service values use
`umbraco-application-cache`.

## Built-in settings

The documented settings live under `Umbraco:CMS:Cache`:

- `ContentTypeKeys`: document type keys whose content should be seeded;
- `DocumentBreadthFirstSeedCount`: number of documents seeded by breadth-first traversal, default
  100;
- `MediaBreadthFirstSeedCount`: same for media, default 100;
- `DocumentSeedBatchSize` / `MediaSeedBatchSize`: startup processing batch sizes, default 100.

Use the project's own schema or installed package to confirm keys before editing configuration. Do
not read or copy secrets-bearing configuration; write only the relevant keys and let the user place
them in the appropriate environment file.

## Choose a bounded strategy

Ask what must feel fast after restart: home page, a landing section, or a small set of campaign
pages is usually enough. Breadth-first count is broad but blunt; document-type seeding is precise
about type but can become huge if the type is common. Batch size trades startup memory/CPU bursts
against completion time; do not tune it without measurement.

State the startup snapshot rule explicitly: provider results are cached at startup. A newly created
item that would match a dynamic rule is not part of the original seed set until restart. Updating an
already seeded item is different: its cache entry is refreshed when it changes.

Do not turn that rule into the stronger but incorrect claim that a newly published item must remain
uncached until restart. In the Umbraco 17.5.3 HybridCache implementation, publish cache-refresh
processing writes the changed document/media node even when its key is not in the seed set. Seed
membership still matters because it controls:

- whether the item is preloaded during startup;
- whether a non-preview entry uses `SeedCacheDuration` rather than the normal local/remote entry
  durations;
- whether the item is seeded again after a full published-memory-cache clear.

A newly created matching item can therefore be cached after publish without being a seed-key member.
It is still correct that it does not join the startup seed-key snapshot until restart. Ordinary lazy
loading remains relevant for items that were not seeded and have not otherwise had their cache entry
written, and rendering/conversion work is still separate from seeding the serialized cache node.

### 17.5.3 boundary

`MaximumLocalCacheItems`, the opt-in bounded L0 cache package and cache-size reporting described in
current docs are available from Umbraco 17.6, not 17.5.3. Do not add those settings or packages to a
17.5.3 project to satisfy a seeding task.

## Done

Tell the user which built-in strategy was selected, why the set is bounded, the expected startup
trade-off, and the exact restart behavior for newly created items.
