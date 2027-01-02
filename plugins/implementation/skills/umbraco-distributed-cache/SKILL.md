---
name: umbraco-distributed-cache
description: >
  Keep cached values correct across load-balanced Umbraco 17+ servers with ICacheRefresher,
  payload/json refreshers, DistributedCache dispatch, IServerMessenger concepts, and cache-refresher
  notifications. Use when publishing fixes data on one server but another still shows the old
  version, a package must invalidate a local cache on every node, batch publishes update only some
  cached entries, or someone asks whether Redis is required for cache invalidation.
  SKIP: caching one value in C# (umbraco-application-cache), published-cache startup warming
  (umbraco-cache-seeding), full response output caching (umbraco-output-caching), generic Redis
  design, non-Umbraco projects and Umbraco before 17.
---

# Distributed cache invalidation

Umbraco distributed caching is about **messages that make each server refresh or remove its own
cache**. It is not automatically a shared memory store.

| Need | Reference |
|---|---|
| Build a refresher and dispatch invalidation | [refreshers-and-messaging.md](references/refreshers-and-messaging.md) |
| Consume Umbraco cache-refresher notification payloads safely | [notification-payloads.md](references/notification-payloads.md) |

**Before writing code, open the matching reference and verify the pinned API.** The old v9 links in
the cache overview are historical context, not the contract for Umbraco 17.5.3.

## Core rules

- Implement or use an `ICacheRefresher` for cache invalidation that must reach every server.
- Dispatch through `DistributedCache`; do not call only local `Clear` methods from the publishing
  node and expect other nodes to change.
- Register custom refreshers with `builder.CacheRefreshers().Add<T>()`.
- Keep `IServerMessenger` conceptual unless building infrastructure; ordinary features use
  `DistributedCache` rather than replacing Umbraco messaging.
- A simulated second in-memory cache is not proof of a real load-balanced cluster.

## Version compatibility

Targets **Umbraco 17+**. Verify refresher and dispatch signatures against the exact minor installed in the user's project.

## Validation

Objective assertions live in [`evals/evals.json`](evals/evals.json); run them with
`umbraco-skill-evaluator`.

Coverage tier: **Documented**. The skill ships no production assets; fixtures support generated-code
build checks but do not prove a live cluster.

The C# snippets in the references are uncompiled excerpts for orientation. Eval builds cover only
code generated in those runs, not these snippets themselves.
