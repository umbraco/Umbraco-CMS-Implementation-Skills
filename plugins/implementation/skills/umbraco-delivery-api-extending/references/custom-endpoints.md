# Custom Delivery API endpoints

Read this to add an endpoint under `/umbraco/delivery/api/v2/` that returns content (or other data)
the way the built-in Delivery API does.

## Building blocks (fetch the docs before implementing)

- **Base classes, attributes, routing** —
  [Custom Delivery API endpoints](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api/custom-delivery-api-endpoints.md)

## Pick the base class

| Base class | Use for | Gives you |
|---|---|---|
| `DeliveryApiControllerBase` | Data that isn't content or media | Delivery API JSON settings and the Delivery API Swagger document. Add `[DeliveryApiAccess]` (or `[DeliveryApiMediaAccess]`) so it obeys `Enabled` and `PublicAccess` |
| `ContentApiItemControllerBase` | Returning content items | Everything `ContentApiControllerBase` gives, plus `HandleMemberAccessAsync`, the member-access check the built-in item endpoints use |
| `ContentApiControllerBase` | Returning content when items are never member-protected | `[DeliveryApiAccess]`, `Accept-Language` and `Start-Item` handling, output caching with `Vary` headers, `ApiPublishedContentCache`, `ApiContentResponseBuilder` |
| `MediaApiControllerBase` | Returning media | The media equivalents |

Every endpoint needs `[ApiVersion("2.0")]` and `[MapToApiVersion("2.0")]`. Give it its own
`[VersionedDeliveryApiRoute("<prefix>")]`, which maps it to `/umbraco/delivery/api/v2/<prefix>/...`
and replaces the content base classes' own `content` prefix, so it doesn't share the built-in routes.
`[ApiExplorerSettings(GroupName = "...")]` gives it its own group in `/umbraco/swagger`. MVC finds the
controller on its own: no composer or registration.

## Steps

1. Copy [`LegacyIdContentApiController.cs`](../assets/LegacyIdContentApiController.cs). Rename it,
   replace `<RoutePrefix>` and `<SwaggerGroup>`, and change the lookup to what the user needs. Keep
   the order of what happens after the lookup:
   1. read through `ApiPublishedContentCache`, which applies preview and the (dis)allowed types;
   2. call `HandleMemberAccessAsync`;
   3. return 404 when `ApiContentResponseBuilder.Build` returns `null`;
   4. call `SetOutputCacheContent` for each item returned, so output caching can evict the
      response when an item is republished.
2. Build, restart, and request the endpoint. Then compare it with the built-in
   `/content/item/{key}` for the same item: same `id` and `route`, and `expand` works.

## Docs corrections (Umbraco 17.5.3)

| Docs snippet | Problem | Use instead |
|---|---|---|
| `ContentDeliveryApiController : ContentApiControllerBase` returning `ApiContentResponseBuilder.Build(content)` straight away | Serves member-protected content to anyone with its key (200 where the built-in endpoint returns 401); also passes a `null` response to `Ok` and never registers the item for output-cache eviction | Derive from `ContentApiItemControllerBase` and follow the four steps above |

## Done

Tell the user: the URL and an example request, the base class and why, that protected content
answers 401 like the built-in endpoints, and the request that proved it, or that none was sent.
