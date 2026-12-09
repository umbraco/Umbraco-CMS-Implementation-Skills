---
name: umbraco-delivery-api-extending
description: >
  Extend the Umbraco 17+ Content Delivery API in C#: custom filter, sort and fetch (selector)
  options backed by DeliveryApiContentIndex, Delivery API output and expansion for a custom property
  editor, and custom endpoints that behave like the built-in ones. Use this whenever the user asks to
  filter or sort Delivery API content by their own property (a picker, tag, date or flag), add a
  query option such as filter=author:{key}, write an IFilterHandler, ISortHandler, ISelectorHandler
  or IContentIndexHandler, shape a property editor's JSON with IDeliveryApiPropertyValueConverter,
  or add a /umbraco/delivery/api endpoint; or when a custom filter returns nothing, everything or
  "Filter option not found". SKIP: enabling, configuring or querying with built-in options
  (umbraco-delivery-api-setup); member login or member authorization for the API
  (umbraco-delivery-api-protected-content); output
  caching (umbraco-content-delivery-api); OpenAPI content type schemas (Umbraco 19+); non-Umbraco projects and Umbraco below 17.
---

# Delivery API extending

Three extension points, each its own C# class. Pick the rows the request touches:

| Task | Reference | Start from |
|---|---|---|
| A new `filter`, `sort` or `fetch` option on `/content`, and the index field behind it | [query-extensions.md](references/query-extensions.md) | [`AuthorFilter.cs`](assets/AuthorFilter.cs), [`ArticleDateSort.cs`](assets/ArticleDateSort.cs) |
| The JSON a custom property editor produces in the Delivery API, with or without `expand` | [property-editor-output.md](references/property-editor-output.md) | [`KeyPickerValueConverter.cs`](assets/KeyPickerValueConverter.cs) |
| An endpoint under `/umbraco/delivery/api/v2/` that returns content like the built-in ones | [custom-endpoints.md](references/custom-endpoints.md) | [`LegacyIdContentApiController.cs`](assets/LegacyIdContentApiController.cs) |

**Before writing any code, open the reference for each row and start from its asset.** The docs'
examples compile but index unpublished drafts, miss upper-case keys, and serve member-protected
content from a custom endpoint; the references say why and the assets don't. When you pass a
correction on, say it comes from this skill.

## Version compatibility

Targets **Umbraco 17+**, Delivery API v2. Content type schemas in OpenAPI
(`DeliveryApi:OpenApi:GenerateContentTypeSchemas`) arrive in Umbraco 19 and are not in any 17.x
release. The Media Delivery API has no query extension model.

## Best practices

- **A query option is two halves.** The index handler decides what goes into
  `DeliveryApiContentIndex`; the query handler turns the request into a lookup on that field. Both
  must name the same field, and the index must be rebuilt after the index handler changes.
- **Endpoints and converters go through the Delivery API's own services**
  (`IApiPublishedContentCache`, `IApiContentResponseBuilder`, `IApiContentRouteBuilder`), and
  endpoints call `HandleMemberAccessAsync`, so preview, disallowed content types, expansion and member
  access stay consistent with the built-in endpoints.
- **Test with a request, not a build.** A handler that compiles can still match nothing. Rebuild the
  index, send the query, and compare the items with what the content says. If no site could be run,
  say which requests weren't made.

## Validation

Objective assertions live in [`evals/evals.json`](evals/evals.json); run them with
`umbraco-skill-evaluator`. Coverage tier: **Asserted** by the `dotnet test` gate on the Clean host
(`examples/extending/`).
