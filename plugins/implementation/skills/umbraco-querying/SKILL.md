---
name: umbraco-querying
description: >
  Strongly typed Models Builder models and published-content queries for Umbraco 17+. Use this
  whenever the user asks to set up or switch the Models Builder mode (InMemoryAuto, SourceCodeAuto,
  Nothing), generate models, move them into a class library, add a property to a generated model,
  use composition interfaces, get content by key or UDI, list children or ancestors of a type, or
  find content by tag. Also use it for models that never generate, a model "could not be found" in
  a controller, "InMemoryAuto requires the Umbraco.Cms.DevelopmentMode.Backoffice package",
  "Invalid models directory", or obsolete Children/Parent warnings. SKIP: rendering values and
  media (umbraco-design-fundamentals); views and controllers (umbraco-templating); content outside
  a request, IContentService (umbraco-services); performance audits (umbraco-common-pitfalls);
  Examine, members, the Delivery API; non-Umbraco; Umbraco < 17.
---

# Umbraco querying

Two halves of one job: the strongly typed models Models Builder generates, and the queries that
read the published cache with them. The references are tasks, not competing approaches; a
controller that lists blog posts by type usually needs both.

| Task | Reference |
|---|---|
| Choose or switch the Models Builder mode, generate models, put them in a class library, extend a model with a partial class, render through a composition interface, fix models that won't generate or compile | [models-builder.md](references/models-builder.md) |
| Pick the entry point (`UmbracoHelper`, `IPublishedContentQuery`), get content by key or UDI, traverse children, ancestors and descendants (typed, per culture), sort and filter, query tags, run a basic search | [querying-content.md](references/querying-content.md) |

**Open the reference for the task before writing any code or configuration.** The Umbraco docs
pages they link are behind Umbraco 17 in places, and the references list the corrections (the docs'
`ChildrenForAllCultures` no longer compiles) and the traps the docs leave out (`SourceCodeAuto`
writes no models at startup until you generate them or a document type or data type changes).
When you pass a correction on, say it comes from this skill, not from a docs page you checked.

## Version compatibility

Targets **Umbraco 17+**. Read the installed `Umbraco.Cms` version from the `.csproj` or
`Directory.Packages.props` before writing code. Code written for 17 should already avoid what 18
removes: the [obsolete traversal properties](references/querying-content.md#traverse-the-tree).

## Best practices

- **Choose the mode by where the models are used.** `InMemoryAuto` models exist only inside views;
  as soon as a controller, service or class library names a model, the site needs source code
  models, with `Nothing` on every environment except the developer's machine.
- **Query by type, not by alias string.** `Children<BlogPost>()` and `BlogPost.ModelTypeAlias`
  break the build when a document type is renamed; `"blogPost"` fails silently at runtime.
- **Read the published cache.** Rendering and listing never go through `IContentService`; which
  cache API to use outside a request is [`umbraco-services`](../umbraco-services/SKILL.md)'s job.

## Validation

Objective assertions live in [`evals/evals.json`](evals/evals.json); run them with
`umbraco-skill-evaluator`, following [`evals/README.md`](evals/README.md). This skill ships no
`assets/`, so its coverage tier is **Documented**: an eval graded the guidance and nothing ran in
the gate. The C#, Razor and JSON lines in the references are uncompiled excerpts; the Umbraco docs
pages they link are the source to start from.
