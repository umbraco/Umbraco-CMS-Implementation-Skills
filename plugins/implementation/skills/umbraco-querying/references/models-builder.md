# Models Builder

Generate strongly typed models for document, media and member types, choose where they are
compiled, and extend them. Reading content with the models is
[querying-content.md](querying-content.md).

## Contents

- [Building blocks](#building-blocks-fetch-the-docs-before-implementing): read first, for the docs pages
- [Choose a mode](#choose-a-mode): read when setting up a site or deciding between `InMemoryAuto`, `SourceCodeAuto` and `Nothing`
- [Switch to source code models](#switch-to-source-code-models): read when a controller or service needs a model, or before going to production
- [Models in a class library](#models-in-a-class-library): read when the models should live outside the web project
- [Extend a model](#extend-a-model): read when adding a computed property to a generated model
- [Composition interfaces](#composition-interfaces): read when a layout or partial should render properties shared through a composition
- [Troubleshooting](#troubleshooting): read when the site won't boot, models don't generate, or a model can't be found
- [Docs corrections](#docs-corrections-umbraco-17): read before copying a snippet from the docs pages
- [Done](#done)

## Building blocks (fetch the docs before implementing)

- **Modes**: [Builder modes](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/templating/modelsbuilder/builder-modes.md)
- **Settings and defaults**: [Models Builder settings](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/configuration/modelsbuildersettings.md)
- **Partial classes, compositions and what not to put in a model**: [Understand and extend](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/templating/modelsbuilder/understand-and-extend.md)
- **Composition interfaces in partials**: [Using interfaces](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/templating/modelsbuilder/using-interfaces.md)

## Choose a mode

`Umbraco:CMS:ModelsBuilder:ModelsMode` takes one of four values. The default, when nothing sets it,
is `InMemoryAuto`.

| Mode | Where the models are | Use it for |
|---|---|---|
| `InMemoryAuto` | Compiled in memory at runtime; **views only** | Sites built entirely in the backoffice, with no C# that names a model |
| `SourceCodeAuto` | `*.generated.cs` files in `~/umbraco/models`, regenerated when a document type or data type changes; you compile them | Development, when controllers, services or tests use the models |
| `SourceCodeManual` | The same files, regenerated only when someone asks | Development, when you want to choose when the files change |
| `Nothing` | Whatever was generated and committed earlier | Every deployed environment |

What each mode needs on 17:

- **`InMemoryAuto`** needs the `Umbraco.Cms.DevelopmentMode.Backoffice` package, `Runtime:Mode` left
  at `BackofficeDevelopment` (the default), and `RazorCompileOnBuild` and `RazorCompileOnPublish`
  set to `false` in the `.csproj`. `dotnet new umbraco` writes all three. Without the package the
  site fails at startup with a `BootFailedException`. The package registers nothing in any other
  runtime mode, so `Development` or `Production` fails with the same exception even when the
  package is installed. C# outside a view can't name an `InMemoryAuto` model: it doesn't exist at
  build time.
- **`SourceCodeAuto` / `SourceCodeManual`** need nothing extra. The generated files are ordinary C#
  in the web project, so a change to a document type needs a rebuild and restart before the new
  model is used.
- **`Nothing`** is required when `Runtime:Mode` is `Production`, and the site then runs on the
  generated files that are in source control. The rest of the production profile is
  [`umbraco-configuration`](../../umbraco-configuration/SKILL.md)'s job.

The usual split, and what `dotnet new umbraco --development-mode IDEDevelopment` writes, is
`Nothing` in `appsettings.json` and `SourceCodeAuto` in `appsettings.Development.json`, with the
generated files committed.

## Switch to source code models

From `InMemoryAuto`, when C# needs a model or the site is heading for production:

1. Set `ModelsMode` to `SourceCodeAuto` in `appsettings.Development.json` and to `Nothing` in
   `appsettings.json`. Remove any other `ModelsMode` override, including in environment variables.
2. Delete the `RazorCompileOnBuild` and `RazorCompileOnPublish` lines from the `.csproj` (the
   template's own comment says to), so a build compiles the views and catches broken ones. The
   `Umbraco.Cms.DevelopmentMode.Backoffice` package registers nothing outside `BackofficeDevelopment`
   runtime mode, so it can stay for local backoffice work or go once no environment uses
   `InMemoryAuto`.
3. Run the site and generate the models once. **`SourceCodeAuto` generates nothing at startup**;
   it writes files only after a document type or data type changes. Generate them from
   **Settings > Models Builder > Generate models**, or with an authenticated
   `POST /umbraco/management/api/v1/models-builder/build`.
4. Check the result, not the response. The build endpoint returns 200 even when generation fails;
   the error is on the Models Builder dashboard (`GET /umbraco/management/api/v1/models-builder/dashboard`
   returns it as `lastError`).
5. Stop the site, build, and start it again. Commit `umbraco/models/*.generated.cs`.

## Models in a class library

Generate straight into another project so controllers and services in other projects can use the
models:

```json
"ModelsBuilder": {
  "ModelsMode": "SourceCodeAuto",
  "ModelsDirectory": "~/../MySite.Models/Generated",
  "AcceptUnsafeModelsDirectory": true,
  "ModelsNamespace": "MySite.Models"
}
```

- A `ModelsDirectory` outside the web project fails with *Invalid models directory* unless
  `AcceptUnsafeModelsDirectory` is `true`. Set both only in the development settings file:
  deployed environments run `Nothing` and write no models.
- The library needs a `PackageReference` to **`Umbraco.Cms.Infrastructure`**, not only
  `Umbraco.Cms.Core`: the generated files use `PublishedModelUtility` and `ImplementPropertyType`
  from it. Pin it to the web project's `Umbraco.Cms` version.
- The web project references the library. When `ModelsNamespace` changes, add
  `@using MySite.Models` to `Views/_ViewImports.cshtml`; the template only imports the default
  `Umbraco.Cms.Web.Common.PublishedModels`.
- Delete the old `umbraco/models` folder from the web project, or the same classes compile twice.

## Extend a model

Models are `partial` classes. Add a file with the same namespace and class name:

```csharp
namespace Umbraco.Cms.Web.Common.PublishedModels; // the ModelsNamespace

public partial class BlogPost
{
    public string DisplayDate => !string.IsNullOrWhiteSpace(TextDate)
        ? TextDate
        : (PublishDate != default ? PublishDate : UpdateDate).ToString("d MMMM yyyy");
}
```

- **Never name the file `*.generated.cs`** and keep it out of the models directory. Each
  generation deletes every `*.generated.cs` file there that it didn't just write.
- Add properties and methods only. Don't add a constructor or redeclare a generated member: models
  are always built through the generated constructor, and a clash breaks the next generation.
- Compute from the model's own values. Navigation, a "home page" property, service calls and
  related content belong in a controller, view component or service
  ([why](../../umbraco-common-pitfalls/references/models-builder-misuse.md)).
- Never hold another content item in a field. A model instance can be cached and shared across
  requests, so a field holding, say, the home page keeps serving the old version after the home
  page is republished.
- Under `InMemoryAuto` the partial must be compiled with the in-memory models, so this needs a
  source code mode.

## Composition interfaces

Each composition generates an interface, `I` + the composition's class name (`SeoProperties` →
`ISeoProperties`), which every document type using the composition implements. A layout is bound to
`IPublishedContent`, so render composition properties through a partial typed to the interface,
and only when the page has the composition:

```cshtml
@* Views/Partials/Seo.cshtml *@
@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage<ISeoProperties>
<title>@Model.MetaTitle</title>
```

```cshtml
@* In the layout *@
@if (Model is ISeoProperties seo)
{
    @await Html.PartialAsync("Seo", seo)
}
```

Rendering the partial for a page whose type lacks the composition throws a model binding error.
In C#, `content is ISeoProperties seo` tests for the composition without knowing the document
type.

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| `BootFailedException`: *InMemoryAuto requires the Umbraco.Cms.DevelopmentMode.Backoffice package* | `InMemoryAuto`, perhaps by default with no `ModelsMode` set, without the package or with `Runtime:Mode` other than `BackofficeDevelopment` ([what it needs](#choose-a-mode)) | Add the package and keep `BackofficeDevelopment`, or switch to a source code mode |
| *ModelsBuilder mode needs to be set to Nothing in production mode* | `Runtime:Mode` is `Production` ([what it needs](#choose-a-mode)) | `Nothing`, with committed models ([`umbraco-configuration`](../../umbraco-configuration/SKILL.md)) |
| CS0246 for a model in a controller or service | `InMemoryAuto`: the model exists only at runtime | [Switch to source code models](#switch-to-source-code-models) |
| `dotnet build -p:RazorCompileOnBuild=true` fails with CS0246 in views | Same cause; expected under `InMemoryAuto` | Verify as [`umbraco-templating`](../../umbraco-templating/SKILL.md) describes; don't change the mode only to make that build pass |
| Switched to `SourceCodeAuto`, `umbraco/models` stays empty | It doesn't generate at startup | Generate once ([step 3](#switch-to-source-code-models)) |
| *Invalid models directory* `ConfigurationException` | `ModelsDirectory` outside the web root | `AcceptUnsafeModelsDirectory: true`, in the development settings only ([Models in a class library](#models-in-a-class-library)) |
| A property added in a partial class disappeared | The file was named `*.generated.cs` in the models directory | Rename it and move it out ([Extend a model](#extend-a-model)) |
| A new property is missing from the model | Models not regenerated, or the site not rebuilt since | Regenerate, rebuild, restart; read the dashboard's last error ([steps 3–5](#switch-to-source-code-models)) |
| Front-end views fail under `InMemoryAuto` after a document type change | In-memory generation failed | The Models Builder dashboard, or `umbraco/Data/TEMP/InMemoryAuto/models.err` |

## Docs corrections (Umbraco 17)

| Docs say | Problem | Do instead |
|---|---|---|
| Builder modes: `InMemoryAuto` described with no mention of a package | Startup fails without a separate package on 17 ([what it needs](#choose-a-mode)) | Keep the package while using `InMemoryAuto` |
| Settings page: `ModelsDirectory` `~/../My.Website.Data/Models/` | Throws *Invalid models directory* on its own | Also set `AcceptUnsafeModelsDirectory: true` |
| Understand and extend: `TextPage.GetModelContentType()` and `GetModelPropertyType(x => x.Header)` | CS7036: both take an `IPublishedContentTypeCache` first | Inject `IPublishedContentTypeCache` and pass it |
| Understand and extend: `that.GetPropertyValue<string>("author")` | CS0117: no such method since Umbraco 8 | Use the generated property, or `Value<string>("author")` |
| Using interfaces: `@Html.Partial("Metatags")` | MVC1000 warning: the synchronous helper can deadlock | `@await Html.PartialAsync(...)` or `<partial name="..." />` |

## Done

Tell the user:

- the mode on each environment and why (models in C# need source code models; production needs
  `Nothing`);
- whether models were generated and from where, and that the generated files must be committed;
- that `SourceCodeAuto` won't create the first models until they generate them or change a
  document type, if they haven't yet;
- for a class library: that it references `Umbraco.Cms.Infrastructure` (the generated files use
  `PublishedModelUtility` from it), and that `AcceptUnsafeModelsDirectory` stays in the development
  settings only (deployed environments run `Nothing` and write no models);
- for a partial class: that its file must not end in `.generated.cs` (generation deletes it), and
  that a model never holds other content in a field (it goes stale after a republish);
- what was built or requested to verify it. If no build or page request ran, say the change is
  unverified rather than working.
