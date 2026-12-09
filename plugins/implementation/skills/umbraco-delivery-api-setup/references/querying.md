# Query the Delivery API

Read this to write any request the front end makes.

## Contents

- [Building blocks](#building-blocks-fetch-the-docs-before-implementing): read first, for the docs pages
- [Endpoints](#endpoints): read to pick between item, items and query
- [Query parameters](#query-parameters): read when listing, filtering, sorting or paging
- [Expand and fields](#expand-and-fields): read when a picker or block comes back without its properties, or a response is too big
- [Headers](#headers): read for multi-site, cultures and preview
- [Media](#media): read when querying the Media Delivery API
- [Docs corrections](#docs-corrections-umbraco-1753): read before copying a request from the docs
- [Testing requests](#testing-requests): read before running a request from a shell

## Building blocks (fetch the docs before implementing)

- **Endpoints, fetch, filter, sort, headers** —
  [Content Delivery API](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api.md)
- **expand and fields in depth, including blocks** —
  [Property expansion and limiting](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api/property-expansion-and-limiting.md)
- **Media endpoints and JSON** —
  [Media Delivery API](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api/media-delivery-api.md)

## Endpoints

All under `/umbraco/delivery/api/v2/content`. `id` is always the item's key (GUID), never the
integer node id.

| Endpoint | Use for | Reads |
|---|---|---|
| `/item/{path}` | A page the front end is routing, e.g. `/item/blog/my-post/` | Published cache |
| `/item/{id}` | One item by key | Published cache |
| `/items?id=..&id=..` | Several items by key | Published cache |
| `?fetch=..&filter=..&sort=..` | Lists: children, descendants, everything of a type | `DeliveryApiContentIndex` |

The `{path}` is the item's `route.path` from an earlier response, relative to its root node.

## Query parameters

- **`fetch`** — one selector: `children:`, `descendants:` or `ancestors:`, followed by a key or a
  path (`fetch=children:/blog/`). `children:/` is the children of the root node. A second `fetch`
  is ignored, not an error. No `fetch` searches all content.
- **`filter`** — repeatable, all must match:
  - `contentType:alias`, negated with `contentType:!alias`;
  - `name:text`, which matches names *containing* the text, not only equal to it;
  - `createDate` and `updateDate` with `>`, `>:` (on or after), `<`, `<:` (on or before), so a range
    is two filters.

  An unknown filter name returns 400.
- **`sort`** — repeatable: `createDate`, `updateDate`, `name`, `level` or `sortOrder`, each `:asc` or
  `:desc`. Without `sort`, order is index relevance, which is not stable, so always sort a list the
  front end pages through. An unknown sort returns 400.
- **`skip` / `take`** — paging. The response's `total` is the full count. The API sets no upper
  limit on `take`, so set one.

## Expand and fields

Pickers (content, media, multinode treepicker) and block editors (Block List, Block Grid, rich text
with blocks) come back **unexpanded**: the picked item's name, route and key, with an empty
`properties` object. Expansion is opt-in, per request:

- `expand=properties[author]`, `expand=properties[author,coverImage]` or `expand=properties[$all]`.
- Nested: `expand=properties[author[properties[picture]]]`.
- A picked **media** item already carries `url`, `width`, `height`, `crops` and `focalPoint` unexpanded.
  Expanding it only adds the media type's own properties (such as `altText`), so an image on a card
  needs no nested expand.
- `fields=properties[title,author]` keeps only those properties. It limits `properties` only: `name`,
  `route`, `id` and `contentType` are always returned.
- `fields` reaches into expanded items: `fields=properties[title,author[properties[title]]]`. The
  nested aliases are properties of the picked item's type, so `name` in there matches nothing.
- Blocks always include their content and settings properties; `expand` and `fields` apply to the
  properties inside them, with the same syntax.

The v1 forms `expand=all` and `expand=property:alias` are not v2 syntax. The v2 endpoints return 200
and expand nothing, so the front end silently gets empty pickers.

## Headers

| Header | Use |
|---|---|
| `Start-Item` | Root node path or key, so `/item/{path}` and `fetch` resolve inside one site of a multi-site install |
| `Accept-Language` | Culture for variant content requested by key or by query. A path already implies its culture, but the header still overrides it |
| `Preview` + `Api-Key` | Drafts; see [preview.md](preview.md) |

## Media

The Media Delivery API has to be enabled on its own (see
[enable-and-configure.md](enable-and-configure.md)) and is smaller than the content one:

- `/umbraco/delivery/api/v2/media` requires `fetch`, and only `children:` works:
  `fetch=children:/` for the media root, `fetch=children:/Folder/Subfolder/` below it.
- Filters: `mediaType:alias` and `name:text`. Sorts: `createDate`, `updateDate`, `name`,
  `sortOrder`.
- `/media/item/{path}` takes the folder names and item name, `/media/items?id=..` several keys.
- `url` is relative to the Umbraco site; prefix the site's host in the front end. Crops and resizing
  are query strings on that URL, served by Umbraco's image processing.

## Docs corrections (Umbraco 17.5.3)

| Docs snippet | Problem | Use instead |
|---|---|---|
| Media page: `/media/item/<path>/&expand=property:author` | `&` instead of `?`, and v1 `expand` syntax that v2 ignores | `/media/item/<path>/?expand=properties[author]` |
| Media page: `/media/item?id=..&id=..` to fetch two items | The multi-item endpoint is `items` | `/media/items?id=..&id=..` |

## Testing requests

- **Unbalanced brackets** in `expand` or `fields` return a 500, not a 400. Count them first.
- The Swagger UI at `/umbraco/swagger` (not in production mode) lists every parameter.

## Done

Tell the user: the request(s) the front end should make, which headers it sends, and what the
response proved (item count, an expanded picker with properties). A paged list always sends `sort`,
because without it the order is index relevance and pages can repeat or skip items. If their
existing code uses the v1 `expand=all` or `expand=property:alias`, say plainly that v2 ignores it and
returns empty pickers, so they replace it everywhere, not only in the request you wrote.
