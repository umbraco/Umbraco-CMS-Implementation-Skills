# Nightly builds

Try a fix or feature before it is released, on a site you can throw away. Nightly builds are
prereleases: never use them in production or against a database you need to keep.

## Building blocks (fetch the docs before implementing)

- **Feed and IDE steps**: [Installing nightly builds](https://docs.umbraco.com/umbraco-cms/17.latest/get-started/installation/installing-nightly-builds.md)

## Steps

1. **Use the feed.** `https://www.myget.org/F/umbraconightly/api/v3/index.json`. For one machine,
   `dotnet nuget add source <feed> -n "Umbraco Nightly"`. For a repo that teammates or CI also
   restore, add it to a `nuget.config` beside the solution instead (`dotnet new nugetconfig`, then
   `dotnet nuget add source <feed> -n "Umbraco Nightly" --configfile nuget.config`), or the restore
   fails everywhere but your machine.
2. **Find the exact version.** `dotnet new install` and package references take no wildcards. List
   the versions with
   `dotnet package search Umbraco.Templates --source <feed> --prerelease --exact-match`, or read
   `https://www.myget.org/F/umbraconightly/api/v3/flatcontainer/umbraco.templates/index.json`, which
   shows each version in full where the search table truncates it. Versions look like
   `17.10.0--rc.preview.163.ge3c4bb6`.
3. **New site:** `dotnet new install Umbraco.Templates@<version> --nuget-source <feed>`, then
   `dotnet new umbraco -n <Name>`. This replaces the installed stable templates; reinstall them
   afterwards with `dotnet new install Umbraco.Templates` (or the pinned version the team uses).
4. **Existing site:** set every `Umbraco.*` package to the nightly version (in
   `Directory.Packages.props` under central package management). The next boot migrates the
   database ([unattended upgrade](unattended.md#unattended-upgrade)): use a copy, because
   migrations are not reversed by going back to the stable packages.

## Docs corrections (Umbraco 17)

| Docs snippet | Problem | Use instead |
|---|---|---|
| `dotnet new install Umbraco.Templates@X.Y.Z--build.N` | Nightly versions on the feed are now `X.Y.Z--rc.preview.N.g<hash>`; there is no `--build.N` version | The exact version from step 2 |

## Done

Tell the user the exact nightly version, where the feed is configured, and how to get back to the
stable templates. Only say the site runs on it if you created and ran it.
