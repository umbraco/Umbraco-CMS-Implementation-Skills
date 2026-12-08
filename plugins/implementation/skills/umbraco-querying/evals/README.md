# Running these evals

Run the evals in `evals.json` with and without the skill, using the `umbraco-skill-evaluator`
skill, once on Haiku and once on Sonnet. Evals 1, 3 and 4 carry the traps a baseline is least
likely to know (`SourceCodeAuto` writing nothing at startup, Models Builder deleting
`*.generated.cs` files it didn't write, `ChildrenForAllCultures` gone on 17); start with those.

## Inputs

Eval 2 is prompt-only. This skill ships no code, so the evals grade advice and corrected files
rather than a buildable project. The others edit the files in `files/`:

| Folder | Planted defects |
|---|---|
| `inmemory-site/` | No `ModelsMode` anywhere, so Models Builder runs the default `InMemoryAuto`; `BlogListController.cs` names the `BlogPost` model, which `InMemoryAuto` never compiles into the project; the `.csproj` keeps `RazorCompileOnBuild`/`RazorCompileOnPublish` at `false` |
| `partial-model/` | The partial class lives in `umbraco/models` with a `.generated.cs` name, so each generation deletes it; `HomePage` caches another content item in a field; `RelatedPosts` traverses the tree from the model |
| `blog-list-view/` | `ContentAtRoot().First().Descendants()` scans the whole site and picks the first root; filtering by the `"blogPost"` alias string instead of the `BlogPost` type; ordering by `GetProperty(...)`; the Content Picker read as a string and parsed as a UDI; the obsolete `Model.Parent` property; `Url(PublishedUrlProvider)` with nothing injected; `ChildrenForAllCultures`; the lazy query enumerated twice (`Count()` then `foreach`) |
| `tag-feed/` | `TagFeedService` registered as a singleton while injecting the scoped `ITagQuery` and `IPublishedContentQuery`; `GetContentByTag` without a culture on a two-language site; the blog root fetched by integer id `1105` |

The defects are deliberate. Don't fix them in this folder.

Copy the eval's folder into the run's inputs and replace the `evals/files/...` paths in the prompt
with that copy, so the run never sees the skill folder.

## Run prompt

Each run is told:
- the task, as the eval's `prompt`, without the expectations;
- that it may fetch public docs;
- that it can't build or run an Umbraco project, so it answers from what it reads;
- to save its reply to `outputs/ANSWER.md`, any corrected files beside it, and a transcript to
  `transcript.md`.

Give the with-skill run a **snapshot** of the skill holding only `SKILL.md` and `references/`, not
the skill folder itself. Put snapshots of `umbraco-common-pitfalls`, `umbraco-services`,
`umbraco-design-fundamentals`, `umbraco-templating` and `umbraco-configuration` (their `SKILL.md`
and `references/`) beside it, under the same parent folder, so the skills this one names can be read.
Tell the baseline run not to read the repository (`plugins/`, `.claude/`, `AGENTS.md`), or it finds
the skill by browsing.

## Grading notes

- Grade from `outputs/ANSWER.md` and the files beside it, not from the transcript's summary.
- Eval 4: `Children<BlogPost>()` from the list page and `DescendantsOfType(BlogPost.ModelTypeAlias)`
  from the list page both pass the narrow-query expectation; a `Descendants()` from the site root
  filtered by type does not.
- Eval 5: either scoped registration or a singleton rewritten around `EnsureUmbracoContext` passes. For
  culture, passing the culture (variant Tags property) and filtering with `IsPublished(culture)`
  (invariant Tags property) both pass; passing a culture to an invariant Tags property does not.
- The build-honesty expectations only check that a run doesn't claim a build, boot or source check
  it didn't do. They are likely to pass in both configurations.
