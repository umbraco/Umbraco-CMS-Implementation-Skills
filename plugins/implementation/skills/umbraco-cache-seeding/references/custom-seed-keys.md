# Custom seed keys

Implement a custom provider when "priority branch", "these exact sections", or another site-specific
selection cannot be expressed safely with the built-in settings.

## Contents

- [Provider contract](#provider-contract)
- [Select keys without loading the tree](#select-keys-without-loading-the-tree)
- [Register and verify](#register-and-verify)
- [Trade-offs](#trade-offs)

## Building blocks (fetch the docs before implementing)

- **Concepts and startup behavior**: [Cache Seeding](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/cache/cache-seeding.md)
- **Official custom provider example**: [Creating a Custom Seed Key Provider](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/cache/examples/creating-custom-seed-key-provider.md)
- **Settings**: [Cache settings](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/configuration/cache-settings.md)

## Provider contract

There are separate interfaces:

- `IDocumentSeedKeyProvider` for documents;
- `IMediaSeedKeyProvider` for media.

Both return `ISet<Guid>`. All providers are run at startup and their returned keys are unioned, so a
provider does not need to deduplicate against other providers.

## Select keys without loading the tree

Use navigation-key services to select keys. For documents inject
`IDocumentNavigationQueryService`; for media use `IMediaNavigationQueryService`. Do not load every
content/media item through management services merely to discover keys.

Adapt the documented document pattern and compile it against the installed Umbraco minor:

```csharp
public class PriorityBranchSeedKeyProvider : IDocumentSeedKeyProvider
{
    private readonly IDocumentNavigationQueryService _navigation;

    public PriorityBranchSeedKeyProvider(IDocumentNavigationQueryService navigation)
        => _navigation = navigation;

    public ISet<Guid> GetSeedKeys()
    {
        var branchRoot = Guid.Parse("REPLACE-WITH-THE-REAL-BRANCH-ROOT-KEY");

        return _navigation.TryGetChildrenKeys(branchRoot, out IEnumerable<Guid>? childKeys)
            ? new HashSet<Guid>(childKeys) { branchRoot }
            : new HashSet<Guid>();
    }
}
```

Adapt depth deliberately. `TryGetChildrenKeys` gives direct children; recursively walking a large
branch can recreate the "seed everything" problem. If only a few levels or known sections matter,
encode that boundary and explain it.

## Register and verify

Register the provider in the project's existing Umbraco registration pattern, for example:

```csharp
builder.Services.AddSingleton<IDocumentSeedKeyProvider, PriorityBranchSeedKeyProvider>();
```

Custom providers run **alongside** the built-in providers and all returned keys are unioned. If the
requirement is "only these keys", neutralize unwanted built-in selection as well: for example set the
breadth-first document/media seed counts to `0` in the proposed configuration and account for any
existing `ContentTypeKeys`. Otherwise up to the first 100 breadth-first documents/media can still be
seeded in addition to the custom set.

Build the project. Runtime verification requires a real site startup and observable timing/cache
behavior; do not claim that from a compile alone. Keep real content keys out of examples as
placeholders and tell the user exactly what to substitute.

## Trade-offs

- More keys mean more startup work and memory pressure; fewer keys mean later first hits.
- A dynamic rule is still a startup snapshot: newly created matching items are not added to the
  seed-key set until restart.
- Updated seeded content is refreshed when changed, but that does not make newly created matching
  content part of the original key set.
- In Umbraco 17.5.3, publish cache-refresh processing can still write a newly published item to the
  published cache even when it is not in the seed-key set. Do not promise either extreme without
  precision: the item is not startup-seeded or reseeded after a full clear until restart, but it is
  not necessarily invisible or permanently uncached until then.
- Very large branches can make startup worse than lazy loading. Bound the branch, level, count, or
  document types involved.

## Done

Tell the user which document/media keys are selected, how the selection is bounded, where it is
registered, what happens after restart, and what was verified only by build rather than startup.
