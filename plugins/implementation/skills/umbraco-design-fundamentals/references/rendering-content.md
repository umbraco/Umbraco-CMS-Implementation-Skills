# Rendering content

Showing the current page's property values, with fallbacks, and querying related content such as
child pages and ancestors. See also [rendering-media.md](rendering-media.md). For the view base class (`UmbracoViewPage<T>`)
and where templates live, see the sibling skill `umbraco-templating`.

**Docs (Umbraco 17, fetch before implementing):** [Rendering Content](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/design/rendering-content.md) · [Querying](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/querying/querying.md)

## Core rules

- **By alias:** `@Model.Value("pageTitle")`. **Typed:** `@(Model.Value<string>("pageTitle"))`,
  `@(Model.Value<IHtmlEncodedString>("bodyContent"))` (needs `@using Umbraco.Cms.Core.Strings;`), and
  `Value<DateTime>`.
- **ModelsBuilder (preferred when on):** `@Model.PageTitle`, `@Model.BodyContent`.
- **Fallbacks** (need `@using Umbraco.Cms.Core.Models.PublishedContent;`):
  - `Fallback.ToDefaultValue` (with `defaultValue:`)
  - `Fallback.ToAncestors`
  - `Fallback.ToLanguage` (needs fallback languages configured)
  - Combined: `Fallback.To(Fallback.Language, Fallback.Ancestors)`, where order matters.
  - With ModelsBuilder: `Model.ValueFor(x => x.PageTitle, fallback: ...)`. It ignores `defaultValue:`
    on Umbraco 17 (the view extension doesn't pass it on), so when you need a default value use
    `Model.Value("pageTitle", fallback: ..., defaultValue: ...)` instead.
- **Querying:** `Model.Children()`, `Ancestors()`, `Descendants()`, plus `Url()` / `Name()` for links.
  Avoid `Descendants()` over large trees on every request. Typed queries, tags, content by key or
  UDI, and Models Builder setup are the
  [`umbraco-querying`](../../umbraco-querying/references/querying-content.md) skill.
- **Rich, editor-composed layouts** use Block List or Block Grid.

## Steps

1. Check the Document Type's property aliases (or ModelsBuilder models) before writing.
2. Render with typed access and add fallbacks where content may be empty.
3. Build if possible. Otherwise say it wasn't verified.

## Done

List which properties render where, and any fallback behaviour the editor should know about.
