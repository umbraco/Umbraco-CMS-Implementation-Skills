# Custom filter, sort and fetch options

Read this to add a `filter`, `sort` or `fetch` option to the `/umbraco/delivery/api/v2/content` query
endpoint.

## Building blocks (fetch the docs before implementing)

- **Selectors, filters, sorts, index handlers, operators** —
  [Extension API for querying](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api/extension-api-for-querying.md)
- **The built-in options and request syntax** — the
  [`umbraco-delivery-api-setup`](../../umbraco-delivery-api-setup/references/querying.md) skill

## How a query option works

- An **`IContentIndexHandler`** declares fields (`GetFields`) and their values per item and culture
  (`GetFieldValues`). Umbraco calls it whenever `DeliveryApiContentIndex` indexes an item, which
  happens on every save as well as on publish and rebuild.
- An **`IFilterHandler`**, **`ISortHandler`** or **`ISelectorHandler`** claims a request value with
  `CanHandle` and turns it into a `FilterOption`, `SortOption` or `SelectorOption` against a field.
  For each value the first handler whose `CanHandle` is true wins.
- Both are found by type scanning: no composer, no registration. One class can implement both halves,
  as the assets do.
- Field types: `StringRaw` (exact match), `StringAnalyzed` (word and "contains" matching),
  `StringSortable` (sorting text), `Number` and `Date` (the only ones the `GreaterThan`/`LessThan`
  operators work on, and the ones that sort as values).
- Several values in one filter (`author:a,b`) are an OR. Repeat the filter for an AND
  (`filter=author:a&filter=author:b`).

## Steps

1. Copy [`AuthorFilter.cs`](../assets/AuthorFilter.cs) (a picker filter) or
   [`ArticleDateSort.cs`](../assets/ArticleDateSort.cs) (a date sort). Rename the class after the
   user's property and replace the placeholders:
   - `<FilterName>` / `<SortName>`: the prefix in the request, without the colon. It must not
     start the same way as a built-in option (`contentType:`, `name:`, `createDate`, `updateDate`,
     `level:`, `sortOrder:`, `children:`, `descendants:`, `ancestors:`).
   - `<FilterFieldName>` / `<SortFieldName>`: the index field, prefixed with something site-specific.
   - `<PickerPropertyAlias>` / `<DatePropertyAlias>`: the property the values come from.
2. Build, deploy, then **rebuild `DeliveryApiContentIndex`** (Settings > Examine Management). A warm
   start only rebuilds empty indexes, so until then the new field has no values and the option
   matches nothing. Rebuild again whenever `GetFields` or `GetFieldValues` changes.
3. Send the query and compare the items with the content: the filtered items are exactly the ones
   that picked the key, an upper-case key gives the same result, and a sort follows the property's
   values.

## A custom selector

A `fetch` option is the same shape with `ISelectorHandler` and `BuildSelectorOption`, which returns a
`SelectorOption` (field name and values). A request takes one `fetch` only, so a custom selector
replaces `children:`/`descendants:` rather than combining with them; when the option narrows a set,
a filter is usually the better fit.

## Things that make a handler match nothing or everything

| Symptom | Cause |
|---|---|
| The option matches nothing | The index wasn't rebuilt after deploying; the value is read from the wrong property or culture; the key's case differs from the indexed value |
| The option matches everything | The query handler's `FieldName` names no index field: Umbraco logs a warning and skips the filter, so the query runs unfiltered |
| The option is ignored for some items | Another handler indexes a field with the same name first. Built-in fields include `name`, `contentType`, `createDate`, `updateDate`, `level`, `sortOrder`, `sortName`, `parentId`, `ancestorIds`, `id` and `culture` |
| `400 Filter option not found` | No handler's `CanHandle` accepted the value: a prefix typo, or the class isn't in a loaded assembly |
| The API filters on edits nobody has published | `GetFieldValues` reads the draft; see *Docs corrections* |

## Docs corrections (Umbraco 17.5.3)

| Docs snippet | Problem | Use instead |
|---|---|---|
| `content.GetValue<bool>("featured")`, `GetValue<GuidUdi>("author")`, `GetValue<DateTime?>("publishDate")` in `GetFieldValues` | Reads the draft. The index is rebuilt from `IContent` on every save, so a saved but unpublished change is what the API filters and sorts on | `property.GetValue(culture, published: true)`, as in the assets |
| `AuthorFilter.BuildFilterOption` passes the request's keys through unchanged | The index holds lower-case keys and `StringRaw` matches exactly, so an upper-case key returns nothing | Parse each value as a `Guid` and pass `ToString("D")` |

## Done

Tell the user:
- the request syntax for each option they now have, with an example;
- that `DeliveryApiContentIndex` must be rebuilt after every deploy that changes a handler, because
  until then the option matches nothing;
- that handler values come from the published version, so drafts don't move items in or out;
- the query that proved it works, or that none was sent.
