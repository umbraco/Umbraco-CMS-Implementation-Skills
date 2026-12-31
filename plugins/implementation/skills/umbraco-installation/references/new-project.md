# New project

Create an Umbraco 17+ project from the `Umbraco.Templates` package and get it to a running
backoffice. For installing with no wizard, add [unattended.md](unattended.md) once the project
exists.

## Contents

- [Building blocks](#building-blocks-fetch-the-docs-before-implementing): the docs pages to fetch first
- [Which Umbraco you get](#which-umbraco-you-get): read before creating any project
- [Template options that matter](#template-options-that-matter): read before passing any `dotnet new umbraco` option
- [IDEs and operating systems](#ides-and-operating-systems): read when the user creates the project from an IDE, or on macOS or Linux (including trusting the dev certificate)
- [Adding to an existing solution](#adding-to-an-existing-solution): read when the repo already has projects
- [First run](#first-run): read when running the site for the first time, or two local sites log each other out
- [Docs corrections](#docs-corrections-umbraco-17): read before following a linked docs page
- [Done](#done): what to tell the user

## Building blocks (fetch the docs before implementing)

- **Requirements**: .NET 10 SDK, SQLite or SQL Server 2016+, database roles:
  [Requirements](https://docs.umbraco.com/umbraco-cms/17.latest/get-started/installation/requirements.md)
- **Templates and CLI install**:
  [Installation](https://docs.umbraco.com/umbraco-cms/17.latest/get-started/installation.md)
- **IDEs**: [Visual Studio](https://docs.umbraco.com/umbraco-cms/17.latest/get-started/installation/visual-studio.md),
  [Visual Studio Code](https://docs.umbraco.com/umbraco-cms/17.latest/get-started/installation/install-umbraco-with-vs-code.md)
- **macOS and Linux**:
  [Running Umbraco on Linux/macOS](https://docs.umbraco.com/umbraco-cms/17.latest/get-started/installation/running-umbraco-on-linux-macos.md)
- **Connection strings**:
  [Connection strings settings](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/configuration/connectionstringssettings.md)

## Which Umbraco you get

The installed `Umbraco.Templates` package decides the Umbraco version of every project it creates,
and only one version of it is installed at a time: installing another replaces it.

| Command | Result (checked November 2026) |
|---|---|
| `dotnet new install Umbraco.Templates` | The latest stable templates, currently 18.x, not 17 |
| `dotnet new umbraco -n Site` | `-r Latest`: that template's own version, pinned exactly (18.3.2 with 18.3.2 templates) |
| `dotnet new umbraco -n Site -r LTS` | `17.*` in `Directory.Packages.props`: a floating version that resolves to whatever 17.x is newest at each restore |
| `dotnet new install Umbraco.Templates::17.8.2` then `dotnet new umbraco -n Site` | Exactly 17.8.2 (the newest 17.x in November 2026) |

So:

1. Ask which version the user wants when they don't say: the current LTS (17) or the latest major.
   Never assume `dotnet new install Umbraco.Templates` gives 17.
2. For an exact version, install that template version (`::<version>` or `@<version>`), then create
   the project. `dotnet package search Umbraco.Templates --exact-match` lists the released versions;
   take the newest in the major you want rather than a version number from memory or from this file.
3. After `-r LTS`, replace `17.*` with the exact version that restored (`dotnet list package`) for
   `Umbraco.Cms` and `Umbraco.Cms.DevelopmentMode.Backoffice`, so every machine and every CI run
   builds the same Umbraco.
4. Check with `dotnet new umbraco -h`, whose `--release` help shows the choices, or read
   `Directory.Packages.props` after creating the project.

## Template options that matter

`dotnet new umbraco -h` lists them all; these are the ones that change the result:

| Option | Default | Notes |
|---|---|---|
| `--development-database-type None\|SQLite\|LocalDB` | `None` | `None` means the first run shows the install wizard. LocalDB is Windows only. Writes the connection string to `appsettings.Development.json` |
| `--friendly-name`, `--email`, `--password` | empty | Unattended install for development: see [unattended.md](unattended.md#from-the-template) |
| `--connection-string`, `--connection-string-provider-name` | empty, `Microsoft.Data.SqlClient` | Writes to `appsettings.json`, the committed file, so don't pass a connection string with a password here |
| `-pm Central\|PerProject` | `Central` | Central creates `Directory.Packages.props` with `CentralPackageFloatingVersionsEnabled`; for an existing solution see [Adding to an existing solution](#adding-to-an-existing-solution) |
| `-dm BackofficeDevelopment\|IDEDevelopment` | `BackofficeDevelopment` | `IDEDevelopment` sets Development mode with `SourceCodeAuto` models locally, and Production mode, `ModelsMode: Nothing` and `UseHttps` in `appsettings.json` |
| `-mm` | `Default` | Models Builder mode; leave it to `-dm` unless the user asks |
| `-da` | false | Enables the Delivery API (`AddDeliveryApi()` plus the setting) |
| `-sk Umbraco.TheStarterKit` | none | Adds the starter kit package |

Package upgrades migrate the database on boot by default: see
[unattended.md](unattended.md#unattended-upgrade).
Don't add `Cache=Shared` to a SQLite connection string: the docs warn it causes `database table
is locked` errors.

## IDEs and operating systems

- **Every IDE needs the templates installed from the CLI first** (`dotnet new install
  Umbraco.Templates`), then lists **Umbraco Project (Umbraco HQ)** in its new-project dialog. The
  same version rules apply.
- **Visual Studio** 2022 17.14 or later; pick .NET 10. The docs warn that changing the solution
  name in the dialog causes a namespace conflict with the CMS, so keep the defaults there.
- **Rider** 2025.3 or later.
- **VS Code**: the C# extension, then *.NET: Generate Assets for Build and Debug*, or run
  `dotnet run` / `dotnet watch` from the terminal.
- **macOS and Linux**: SQLite, or SQL Server in a container. Trust the development certificate
  with `dotnet dev-certs https --trust` where the OS supports it.

## Adding to an existing solution

Create the Umbraco project with the template inside the solution folder and add it with `dotnet
sln add`, rather than adding `Umbraco.Cms` to an existing web project: the template's `Program.cs`,
`appsettings` and `.csproj` settings are what a working site needs, and there is no docs page for
wiring them by hand.

- Solution without central package management: `-pm PerProject`.
- Solution with central package management: let the template create its `Directory.Packages.props`,
  then move its entries into the solution's file and delete the project's copy.

## First run

1. `dotnet run` from the folder holding the `.csproj`; the console prints the URL.
2. Without a development database or unattended settings, the browser shows the install wizard: it
   asks for the admin user and the database (SQLite, or a SQL Server connection string).
3. Cookies are shared between sites on `localhost` whatever the port, so two local backoffices log
   each other out. Give each site its own cookie names: see *Site name* in the
   [security settings](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/configuration/securitysettings.md).

## Docs corrections (Umbraco 17)

| Docs snippet | Problem | Use instead |
|---|---|---|
| "Once you create a new project it will use SQLite by default on Linux/macOS" | `--development-database-type` defaults to `None` on every OS: the wizard runs and offers SQLite | Pass `--development-database-type SQLite` to skip choosing it |

## Done

Tell the user which Umbraco version the project uses and that it is pinned, the database it uses,
how the first admin user is created (wizard or unattended), and the command to run it. Only say it
installed if you ran it and the backoffice login page loaded.
