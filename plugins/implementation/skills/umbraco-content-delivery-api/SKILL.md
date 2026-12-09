---
name: umbraco-content-delivery-api
description: >
  Router for headless Umbraco 17+ work with the Content Delivery API: sends each task to the skill
  that owns it (umbraco-delivery-api-setup, umbraco-delivery-api-extending,
  umbraco-delivery-api-protected-content, and umbraco-security for CORS) and triages Delivery API
  symptoms that could belong to any of them. Use this whenever a request spans several Delivery API
  areas, such as planning or reviewing a headless build with Next.js, Nuxt, a SPA or a mobile app,
  or when it is unclear which area a problem belongs to: empty query results, 401 or 403, pickers
  without properties, CORS errors or stale content after publishing. Also use it for Delivery API
  output caching and for webhooks that tell a front end to refresh when content is published.
  SKIP: a task that sits in one of those skills alone (use it directly); Razor-rendered sites
  (umbraco-templating); the Management API; non-Umbraco projects and Umbraco below 17.
---

# Umbraco Content Delivery API

## Route first

Split the request into topics and open the skill for each one before writing anything: the routed
skills ship runtime-tested code, and their references correct the Umbraco docs where they are
wrong. A headless build or review usually touches several rows. Read the reference for each row
too, and carry its pitfalls into your answer: a plan that only names the skill leaves the reader to
rediscover them.

| Topic | Go to |
|---|---|
| Turning the API on, `PublicAccess` and the API key, hiding content types, the Media Delivery API | `umbraco-delivery-api-setup` |
| Querying: items, children, filter, sort, paging, `expand` and `fields`, `Start-Item` and `Accept-Language` | `umbraco-delivery-api-setup` |
| Draft preview, and a "Save and preview" button that opens the external front end | `umbraco-delivery-api-setup` |
| A `filter`, `sort` or `fetch` option of your own, a custom property editor's JSON, an endpoint of your own under the API | `umbraco-delivery-api-extending` |
| Members-only content: member sign-in from the front end, or a back end reading it as an API member | `umbraco-delivery-api-protected-content` |
| A browser front end on another origin calling the API | `umbraco-security` → `references/cors.md` |
| Caching API responses on the Umbraco server | No skill yet: [Output caching](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api/output-caching.md). Off by default; turn it on with `DeliveryApi:OutputCache:Enabled`, and optionally set `ContentDuration` and `MediaDuration`. Publishing evicts cached responses that contain the changed item, but a cached list only picks up a newly published item when `ContentDuration` expires, so keep it short where listings matter |
| Telling the front end to refresh or rebuild when content is published | No skill yet: Umbraco's built-in [Webhooks](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/webhooks.md) (Settings > Webhooks) |

## Decide where the secrets live first

The API key (it unlocks drafts, and the whole API when `PublicAccess` is `false`) and any API
member's client secret belong on a server. Settle early whether the front end has a server of its
own (Next.js, Nuxt, a backend-for-frontend) or is browser-only, because that decides how preview,
member sign-in and CORS are built, and each routed skill assumes it. Preview is the same kind of
decision: the front end's server turns it on from a signed link or its own draft mode, never from a
query string anyone can add.

## Symptoms that could belong to any area

| Symptom | Open |
|---|---|
| A list query (`/content?...`) returns `total: 0`, but `/content/item/{path}` works | The index wasn't rebuilt after the last change to what it holds. Follow the rebuild step in whichever changed: the API or its content type lists (`umbraco-delivery-api-setup` → `references/enable-and-configure.md`), member authorization (`umbraco-delivery-api-protected-content` → `references/access-rules.md`), an index handler (`umbraco-delivery-api-extending` → `references/query-extensions.md`) |
| A custom `filter` or `sort` matches nothing, matches everything, or answers "Filter option not found" | `umbraco-delivery-api-extending` → `references/query-extensions.md` |
| 401 with no member involved: every request, preview requests, or media | `umbraco-delivery-api-setup` → `references/enable-and-configure.md` |
| 401 or 403 on protected content, with or without a member token | `umbraco-delivery-api-protected-content` → `references/access-rules.md` |
| A picker or block comes back without its properties | `umbraco-delivery-api-setup` → `references/querying.md` |
| A CORS error in the browser console | `umbraco-security` → `references/cors.md` |

## Version compatibility

Targets **Umbraco 17+** and the `v2` Delivery API endpoints.

## Validation

Objective assertions live in [`evals/evals.json`](evals/evals.json); run them with
`umbraco-skill-evaluator`. [`evals/README.md`](evals/README.md) has the inputs and run rules. This
skill ships no `assets/`, so no runtime gate applies: its coverage tier is **Documented**, meaning
an eval graded the guidance and no code was run. The skills it routes to carry their own runtime
gates.
