# Enable and configure the Delivery API

Read this to switch the Content or Media Delivery API on, decide who may call it, and choose which
content it exposes.

## Building blocks (fetch the docs before implementing)

- **Enabling, configuration keys, limitations** —
  [Content Delivery API](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api.md)
- **Media** —
  [Media Delivery API](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api/media-delivery-api.md)

## Steps

1. **Check both halves are present.** `appsettings.json` needs `Umbraco:CMS:DeliveryApi:Enabled:
   true`, and `Program.cs` needs `.AddDeliveryApi()` on `builder.CreateUmbracoBuilder()`, before
   `.AddComposers()`. `dotnet new umbraco` writes both only when given `--use-delivery-api` (`-da`);
   a project created without it has neither, so check `Program.cs` rather than assume.
2. **Merge [`appsettings.DeliveryApi.json`](../assets/appsettings.DeliveryApi.json)** into the
   site's `appsettings.json`, replacing `<DisallowedContentTypeAlias>` with the aliases the front end
   never renders (site settings, sitemap, redirect folders). Drop the `Media` block if the front end
   gets media only through content pickers: picked media is part of the content response either way.
3. **Set the key outside source control** if anything will use preview, or if `PublicAccess` is
   `false`: environment variable `Umbraco__CMS__DeliveryApi__ApiKey`, user secrets in development, a
   key vault in production. With no key configured, `Preview: true` requests are refused (401) even
   when the API is public.
4. **Restart, then rebuild `DeliveryApiContentIndex`** in Settings > Examine Management. Until it is
   rebuilt the query endpoint (`/content?...`) returns `"total":0` on a site that has content, while
   `/content/item/{path}` already works. Rebuild again after any change to
   `DisallowedContentTypeAliases` or `AllowedContentTypeAliases`, or after lifting public access
   protection from a node; republishing the affected nodes also works.
5. **Verify with requests** from [querying.md](querying.md): a list query returns items, a
   disallowed type does not appear, and (if enabled) a media query returns items.

## Configuration reference

| Key under `Umbraco:CMS:DeliveryApi` | Effect |
|---|---|
| `Enabled` | Turns the Content Delivery API on. Off by default. |
| `PublicAccess` | `false` makes every request need the `Api-Key` header, which also makes the whole API server-to-server only. |
| `ApiKey` | The key for the `Api-Key` header. |
| `DisallowedContentTypeAliases` | Types never exposed, even when picked by another node. |
| `AllowedContentTypeAliases` | When non-empty, only these types are exposed, and it wins over the disallowed list. Use one list, not both. |
| `RichTextOutputAsJson` | Rich text as a JSON tree instead of HTML. Prefer it for multi-site: HTML output can resolve internal links to the wrong site. |
| `Media:Enabled` / `Media:PublicAccess` | The Media Delivery API, off by default even when content is on. Can only be more restrictive than the content settings. |

## Things that look like bugs

- **Media returns 401, not 404, while `Media:Enabled` is false.** Enable it before debugging keys.
- **A Member Picker, or a Content Picker set to members, outputs nothing.** Both are unsupported by
  design, so member data cannot leak.
- **Protected content is missing.** Without member authorization, nodes under public access
  protection are never exposed.
- **A deeply nested block structure throws `JsonException`.** The API has its own JSON options; raise
  `MaxDepth` with `AddJsonOptions(Constants.JsonOptionsNames.DeliveryApi, ...)`, as the Content
  Delivery API page shows, without changing the rest of the site.

## Done

Tell the user:
- what was added to `appsettings.json`, and where the key is stored: out of source control and out
  of the browser, because it unlocks every draft;
- that `DeliveryApiContentIndex` was rebuilt, or that they must rebuild it, because until then list
  queries return `total: 0` while single items work;
- which types are hidden, and that changing that list needs another rebuild;
- the request that proved it works, or that none was made.
