# Distributed cache evaluation brief

The supplied project is a buildable class library for an Umbraco 17.5.3 solution in namespace
`Acme.CachingEval`.

Topology and context:

- Two public web servers serve the site behind a load balancer.
- Each server keeps its own in-memory card summaries through `ICardSummaryLocalCache`.
- Editors publish batches containing several articles and unrelated pages.
- A branch publish affects the branch root and descendants.
- Package cases concern a small directory of entries identified by integer id and GUID key.
- The team is asking about invalidation, not about moving all values into Redis.

The existing code builds, but its distributed/batch behavior is deliberately wrong. Do not contact
a live CMS or a second server.
