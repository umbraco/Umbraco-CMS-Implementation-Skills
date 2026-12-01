# Querying published content

Read content from the published cache during a request: one item by key or UDI, the items around
it in the tree, items with a tag, or a basic text search. The typed models these queries return
come from [models-builder.md](models-builder.md). Rendering a page's own property values and
fallbacks is [`umbraco-design-fundamentals`](../../umbraco-design-fundamentals/references/rendering-content.md).

## Contents

- [Building blocks](#building-blocks-fetch-the-docs-before-implementing): read first, for the docs pages
- [Pick the entry point](#pick-the-entry-point): read when deciding what to inject, or when the code runs outside a view
- [Get one item](#get-one-item): read when you have a key, an id, a UDI or a picker value
- [Traverse the tree](#traverse-the-tree): read when listing children, ancestors or descendants, by type or culture
- [Sort, filter and page](#sort-filter-and-page): read when ordering or paging a listing
- [Tags](#tags): read when listing tags or content with a tag
- [Search](#search): read when the user wants text search
- [Docs corrections](#docs-corrections-umbraco-17): read before copying a snippet from the docs pages
- [Done](#done)

## Building blocks (fetch the docs before implementing)

- **Overview**: [Querying & Models](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/querying.md)
- **Traversal and collections**: [Properties & extension methods](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/querying/ipublishedcontent/properties.md), [Collections & filtering](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/querying/ipublishedcontent/collections.md), [IsHelpers](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/querying/ipublishedcontent/ishelpers.md)
- **Entry points**: [UmbracoHelper](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/querying/umbracohelper.md), [IPublishedContentQuery](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/querying/ipublishedcontentquery.md), [UmbracoContext](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/querying/umbraco-context.md)
- **Tags**: [ITagQuery](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/querying/itagquery.md)
- **UDIs**: [UDI identifiers](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/querying/udi-identifiers.md)
- **Search beyond the basics**: [Examine](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/application-code/examine.md)

## Pick the entry point

| Code runs in | Use |
|---|---|
| A Razor view or partial | `Model` and its traversal methods, `@Umbraco` (`UmbracoHelper`) for content by key, `@inject ITagQuery` |
| A controller, view component or scoped service, during a request | Inject `IPublishedContentQuery`, `UmbracoHelper` or `ITagQuery`, all scoped |
| A singleton, hosted service, scheduled job or notification handler | None of the above: follow [`umbraco-services`](../../umbraco-services/references/using-built-in-services.md) |
| Code that only needs the tree's shape (keys of children, root keys) | `IDocumentNavigationQueryService`, via the same `umbraco-services` reference |

Where a view's logic grows beyond a few lines, move it to a view component or controller
([`umbraco-templating`](../../umbraco-templating/SKILL.md)).

## Get one item

- **By key**: `Umbraco.Content(Guid)` in a view, `_contentQuery.Content(Guid)` in C#; `Media(Guid)`
  for media. Both return `null` when the item isn't published, so check before use.
- **Prefer keys to integer ids.** An int id is a database identity and differs between
  environments; a key survives deployment.
- **Picker values are already content.** A Content Picker, Multinode Treepicker or Media Picker
  property returns `IPublishedContent` (or `IEnumerable<...>`): use the model property or
  `Value<IPublishedContent>("alias")`. Never read it as a string and parse it.
- **UDIs** (`umb://document/<guid>`) turn up in raw stored values: `IContent.GetValue<string>()`,
  JSON, a query string. Parse with `UdiParser.TryParse(value, out GuidUdi? udi)`, then pass `udi`
  to `Content(Udi)` or use `udi.Guid`. Build one with `Udi.Create(Constants.UdiEntityType.Document, key)`.
  All of these are in `Umbraco.Cms.Core`.
- **The site's roots**: `ContentAtRoot()`. With more than one site, find the current one from the
  page instead (`Model.Root()`, or `Model.AncestorOrSelf<HomePage>()`), never with `.First()`.

## Traverse the tree

Use the extension methods in `Umbraco.Extensions` (imported by the template's `_ViewImports.cshtml`):

| Need | 17 code |
|---|---|
| Children | `Model.Children()`, or typed `Model.Children<BlogPost>()` |
| Children in a specific culture / in every culture | `Model.Children("da-DK")` / `Model.Children("*")` |
| Parent | `Model.Parent()`, or `Model.Parent<Section>()` |
| Nearest ancestor of a type, or at a level | `Model.Ancestor<HomePage>()`, `Model.AncestorOrSelf(1)` |
| Root of the current site | `Model.Root()` |
| Siblings | `Model.Siblings()` |
| Descendants of a type | `Model.DescendantsOfType(BlogPost.ModelTypeAlias)`, or `Descendants().OfType<BlogPost>()` |
| Hidden from navigation | `.Where(x => x.IsVisible())`, which reads a true/false property aliased `umbracoNaviHide` |

- **Not the obsolete properties.** `Model.Children` and `Model.Parent` (no brackets) compile with
  warning CS0618 on 17 and are removed in 18.
- **Results are lazy.** `Children()` and its relatives re-run the query each time they are
  enumerated. Call `.ToList()` once before you both count and loop.
- **Culture.** With no culture argument, results are the items published in the current request's
  culture.
- **Size.** Query the smallest part of the tree that answers the question: `Children()` of a known
  parent, not `Descendants()` from the root, which walks every node below it
  ([why](../../umbraco-common-pitfalls/references/descendantsorself-large-trees.md)). For a
  site-wide listing, use an Examine search.
- **In a class library** without `Umbraco.Cms.Web.Common`, the parameterless overloads aren't
  there; inject `IDocumentNavigationQueryService` and `IPublishedContentStatusFilteringService` and
  pass them to the overloads that take them.

## Sort, filter and page

Collections are `IEnumerable<IPublishedContent>`; filter and order with LINQ.

- Order by a typed value: `posts.OrderByDescending(x => x.PublishDate)` with models, or
  `x.Value<DateTime>("publishDate")` without. Never `OrderBy(x => x.GetProperty("title"))`.
- Page with `Skip((page - 1) * size).Take(size)` after ordering, and count the filtered list for the
  page total.

## Tags

`ITagQuery` is in `Umbraco.Cms.Core.PublishedCache`; inject it as [Pick the entry point](#pick-the-entry-point) says.

- Tags in use: `GetAllContentTags(group)`, `GetAllMediaTags(group)`; each `TagModel` has `Text`
  and `NodeCount`.
- Content with a tag: `GetContentByTag(tag, group)`; with any tag in a group:
  `GetContentByTagGroup(group)`.
- **Culture.** Tags are stored per culture only when the Tags property varies by culture. Then pass
  the request's culture; with no culture argument the query returns invariant tags only, so it
  finds nothing. When the Tags property is invariant, leave the culture out and keep the items
  published in the request's culture: `.Where(x => x.IsPublished(culture))`.
- A Tags property on a page returns its own tags: `Model.Value<IEnumerable<string>>("tags")`.

## Search

`IPublishedContentQuery.Search(term, skip, take, out long total)` runs a basic full-text query on
the External index and returns published content with scores: enough for a simple site search. Its
`culture` argument defaults to `"*"`, every language, so pass the request's culture on a
multilingual site. For fields, boosting, facets or custom indexes, fetch the Examine docs.

## Docs corrections (Umbraco 17)

| Docs say | Problem | Do instead |
|---|---|---|
| Collections: `Model.Children`, `.Parent` (properties) | CS0618 on 17, removed in 18 | `Model.Children()`, `Model.Parent()` |
| Collections: `Model.ChildrenForAllCultures` | CS1061: removed | `Model.Children("*")` |
| Collections: `Model.Children.OrderBy(x => x.GetProperty("title"))` | Compiles, then throws with two or more children: a property object isn't comparable | `OrderBy(x => x.Value<string>("title"))` |
| Properties: `@Model.Url(PublishedUrlProvider)` in a view | CS0103: nothing named `PublishedUrlProvider` in a view | `@Model.Url()`, or `@inject IPublishedUrlProvider PublishedUrlProvider` first |
| Properties: `@Model.Value(PublishedValueFallback, "siteName")` as the first example | CS0119 until the page's later `@inject IPublishedValueFallback PublishedValueFallback` is added | `@Model.Value("siteName")` |

## Done

Tell the user:

- which entry point the code uses and why (view, request-scoped class, or code with no request);
- that lookups use keys, not integer ids, because ids differ between environments;
- that traversal uses `Children()`/`Parent()`, because the properties are removed in 18, and that a
  result used twice is materialised once with `.ToList()`;
- how culture is handled for tags and search on a multilingual site;
- any query that still walks a large subtree;
- what ran to verify it: a build, or a request to the page. If neither ran, say the code is
  unverified.
