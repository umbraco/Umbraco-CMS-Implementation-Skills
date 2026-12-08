# Enable and configure the Delivery API

Read this to switch the Content or Media Delivery API on, decide who may call it, and choose which
content it exposes.

## Building blocks (fetch the docs before implementing)

- **Enabling, every configuration key, limitations** —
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
   never renders (site settings, sitemap, redirect folders), or list only what it does render in
   `AllowedContentTypeAliases`, which wins over the disallowed list; use one, not both. Drop the
   `Media` block if the front end gets media only through content pickers: picked media is part of
   the content response either way.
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

## Things that look like bugs

- **Media returns 401, not 404, while `Media:Enabled` is false.** Enable it before debugging keys.
- **Protected content is missing.** Without member authorization, nodes under public access
  protection are never exposed. The `umbraco-delivery-api-protected-content` skill turns it on.

## Done

Tell the user:
- what was added to `appsettings.json`, and where the key is stored: out of source control and out
  of the browser, because it unlocks every draft;
- that `DeliveryApiContentIndex` was rebuilt, or that they must rebuild it, because until then list
  queries return `total: 0` while single items work;
- which types are hidden, and that changing that list needs another rebuild;
- the request that proved it works, or that none was made.
