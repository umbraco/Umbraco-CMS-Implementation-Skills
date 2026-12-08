# Preview drafts on a headless front end

Read this to show drafts on the front end (the Delivery API returning drafts to the front end's
server) or to add an external "Save and preview" option that opens the front end's preview route.

## Building blocks (fetch the docs before implementing)

- **The `Preview` header** — Preview section of
  [Content Delivery API](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api.md)
- **External preview options** —
  [Additional preview environments support](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api/additional-preview-environments-support.md)
- **The manifest kind** —
  [Workspace action menu items](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/backoffice-extensions/extending-overview/extension-types/workspaces/workspace-action-menu-items.md)

## Draft content from the API

- Send `Preview: true` and `Api-Key: <key>` to any content endpoint; set the key as in
  [enable-and-configure.md](enable-and-configure.md) step 3.
- Preview pages are never cached or indexed: `Cache-Control: no-store` and `noindex` on the front
  end's preview route.

## "Save and preview" for the external front end

Start from the three assets:

1. [`ExternalPreviewUrlProvider.cs`](../assets/ExternalPreviewUrlProvider.cs) — an `IUrlProvider`
   whose `GetPreviewUrlAsync` builds the front end's preview URL. `GetUrl` returns `null`, so
   Umbraco's own providers still build every public URL. Replace `<Namespace>` and
   `<PreviewProviderAlias>`.
2. [`ExternalPreviewComposer.cs`](../assets/ExternalPreviewComposer.cs) — binds the `ExternalPreview`
   settings section and registers the provider with `AddUrlProvider<T>()`.
3. [`umbraco-package.json`](../assets/umbraco-package.json) — goes at
   `App_Plugins/<PreviewProviderAlias>/umbraco-package.json`. A `workspaceActionMenuItem` of kind
   `previewOption` on `Umb.WorkspaceAction.Document.SaveAndPreview`. Its `meta.urlProviderAlias` must
   equal the provider's `Alias`, or the option shows and does nothing. A `weight` above 100 makes it
   replace the default preview instead of sitting beside it.

Then set `ExternalPreview:BaseUrl` and `ExternalPreview:SigningSecret` (`ExternalPreviewSettings` in
the provider asset), with the secret outside source control.

Until both are set the provider returns no URL, so the code can ship before the front end is ready.

**What the link carries.** The URL opens in the editor's browser and is kept in its history, so it
must never contain the Delivery API key. Give the front end the payload format and verification steps
documented on `ExternalPreviewUrlProvider.Sign`.

## Docs corrections (Umbraco 17.5.3)

| Docs snippet | Problem | Use instead |
|---|---|---|
| `private async Task<string> GetPreviewTokenAsync() { // ... }` | No return statement: CS0161, the provider does not compile | The asset's `Sign` method, or return a token from your auth call |
| "If the API key is not applied ... the unpublished content will not be included" | `Preview: true` without a valid key returns 401, not published content | Treat 401 on a preview request as a missing or wrong key |

## Verify

Build the project (`dotnet build`). In the backoffice, open a document: the arrow on "Save and
preview" lists the new option, and choosing it opens a signed URL on `BaseUrl`. If the backoffice
could not be run, say so rather than calling the option verified.

## Done

Tell the user:
- where the three files went, and the two settings to set, with the secret outside source control;
- the payload the front end must verify, and that the link carries a signature, never the API key,
  because the link stays in the editor's browser history;
- that only the front end's server sends `Api-Key`, because the key unlocks every draft;
- that the option was not seen in a live backoffice, if it wasn't.
