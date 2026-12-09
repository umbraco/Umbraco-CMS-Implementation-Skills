---
name: umbraco-delivery-api-setup
description: >
  Set up and query the Umbraco 17+ Content and Media Delivery API for a headless front end
  (Next.js, Nuxt or another head), including draft preview and an external "Save and preview" button.
  Use this whenever the user asks to go headless with Umbraco, enable or configure the Delivery API,
  set the API key or PublicAccess, hide content types from the API,
  get content or media as JSON, query, filter, sort or page content from a front end, expand a picker
  or block, query one site or culture (Start-Item, Accept-Language), preview drafts
  on a headless site, or asks why the Delivery API returns no items, 401, or pickers without their
  properties.
  SKIP: custom query options, endpoints or property output (umbraco-delivery-api-extending);
  member-protected content and member login through the API (umbraco-delivery-api-protected-content);
  Delivery API output caching (umbraco-content-delivery-api); CORS
  (umbraco-security); Razor-rendered sites (umbraco-templating); non-Umbraco projects and Umbraco
  below 17.
---

# Delivery API setup

The Delivery API serves published content and media as JSON at `/umbraco/delivery/api/v2/`. Setting
it up is configuration plus a few query conventions; the code this skill ships is optional (sample
requests, and a preview button for an external front end). Pick the rows the request touches:

| Task | Reference | Start from |
|---|---|---|
| Turn it on, control access, hide content types, enable media, raise the JSON depth limit | [enable-and-configure.md](references/enable-and-configure.md) | [`appsettings.DeliveryApi.json`](assets/appsettings.DeliveryApi.json) |
| Get one item, list children, filter, sort, page, expand pickers and blocks, limit fields, multi-site and culture headers, media queries | [querying.md](references/querying.md) | [`delivery-api.http`](assets/delivery-api.http) |
| Draft content, and a "Save and preview" option that opens the external front end | [preview.md](references/preview.md) | [`ExternalPreviewUrlProvider.cs`](assets/ExternalPreviewUrlProvider.cs), [`ExternalPreviewComposer.cs`](assets/ExternalPreviewComposer.cs), [`umbraco-package.json`](assets/umbraco-package.json) |

**Before writing config, queries or code, open the reference for each row and start from its
asset.** They cover the traps that make the API look broken while returning 200: an index that was
never rebuilt, and the v1 `expand=property:alias` syntax, which v2
ignores without an error. When you pass a correction on, say it comes from this skill.

## Version compatibility

Targets **Umbraco 17+** and the `v2` endpoints. `IUrlProvider.GetPreviewUrlAsync`, which the
external preview option is built on, is new in 17.0.

## Best practices

- **The API key is a server-side secret.** It unlocks drafts (and the whole API when
  `PublicAccess` is false), so it lives in a secret store and is sent only from the front end's
  server. Browser calls stay on public, published content. CORS and the wider key rules are in the
  `umbraco-security` skill.
- **Expose only what a front end renders.** Settings nodes, sitemaps and other system types go in
  `DisallowedContentTypeAliases` (or the whole API in `AllowedContentTypeAliases`).
- **Ask for less.** List pages use `fields` and an explicit `take`; expand only the pickers the page
  shows.
- **Prove it with a request.** Setup is done when a request returns the expected items. If no site
  could be run, say which requests were not made.

## Validation

Objective assertions live in [`evals/evals.json`](evals/evals.json); run them with
`umbraco-skill-evaluator`. Coverage tier: **Asserted** by the `dotnet test` gate on the Clean host
(`examples/delivery-api/`), except `appsettings.DeliveryApi.json`, which is **Bound** (strictly bound
into `DeliveryApiSettings`, not booted).
