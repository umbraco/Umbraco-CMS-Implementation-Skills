# Unattended install and upgrade

Install Umbraco 17+ into an empty database, and upgrade it, with no install wizard: for CI and
test hosts, containers, scripted environments, and a fresh clone on a developer machine. Create
the project first with [new-project.md](new-project.md).

## Contents

- [Building blocks](#building-blocks-fetch-the-docs-before-implementing): the docs pages to fetch first
- [When an unattended install runs](#when-an-unattended-install-runs): read when nothing happens or the wizard still appears
- [The admin user](#the-admin-user): read before choosing the credentials
- [From the template](#from-the-template): read when creating the project with `--friendly-name`, `--email` and `--password`, or deciding where its credentials live
- [CI, tests and containers](#ci-tests-and-containers): read for any automated environment
- [Files Umbraco writes during install](#files-umbraco-writes-during-install): read when the repo is tracked or the filesystem is read-only
- [Unattended upgrade](#unattended-upgrade): read for package upgrades and load-balanced sites
- [Docs corrections](#docs-corrections-umbraco-17): read before following a linked docs page
- [Done](#done): what to tell the user

## Building blocks (fetch the docs before implementing)

- **Unattended install**: [Unattended installs](https://docs.umbraco.com/umbraco-cms/17.latest/get-started/installation/unattended-install.md)
- **Every setting**: [Unattended settings](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/configuration/unattendedsettings.md)
- **Upgrades**: [Upgrade unattended](https://docs.umbraco.com/umbraco-cms/17.latest/get-started/upgrading-and-migrating/upgrade-unattended.md)

## When an unattended install runs

Umbraco 17.8.2's `UnattendedInstaller` installs only when **all** of these hold, and gives up
without an error of its own when one doesn't:

| Condition | If it fails |
|---|---|
| `Umbraco:CMS:Unattended:InstallUnattended` is `true` | Nothing happens; the wizard runs as usual |
| `ConnectionStrings:umbracoDbDSN` (and `umbracoDbDSN_ProviderName`, `Microsoft.Data.Sqlite` for SQLite) is set | Nothing happens |
| The database exists or can be created. SQLite and LocalDB files are created automatically, and so is a missing SQL Server database, as long as SQL Server is reachable and the login has `CREATE DATABASE` permission. Azure SQL databases are never created | The install can't start; if SQL Server itself isn't up yet, creating the database throws and the boot fails |
| Umbraco can connect: it tries 5 times, one second apart | It stops trying without installing |
| The database has no Umbraco tables | Skipped. The install runs **once**; editing the settings afterwards changes nothing |

On SQLite, the first boot logs `SQLite Error 14: 'unable to open database file'` a few times before
the file exists. That is expected; look for `Unattended install completed.` instead.

## The admin user

`UnattendedUserName`, `UnattendedUserEmail` and `UnattendedUserPassword` configure the one admin
user the install creates.

- **All three or none.** Setting one or two fails options validation at boot. Setting none installs
  the schema but leaves the admin without a usable password, so nobody can log in.
- **The password must pass the user password policy**, by default at least 10 characters
  (`Umbraco:CMS:Security:UserPassword`). A shorter one fails *after* the schema is committed:
  1. First boot: the tables are created, then `Could not reset password: The password must be at
     least 10 characters long`, and the site returns a boot failure.
  2. Next boot: the tables exist, so the install is skipped. The site runs, but the admin has the
     configured name and email and no usable password.

  To recover, stop the site, fix the password, empty the database (delete the SQLite file under
  `umbraco/Data/`, or drop and recreate the SQL Server database) and boot again.
- `UnattendedTelemetryLevel` is `Minimal`, `Basic` or `Detailed` (default).
- **Keep the password out of committed files.** As environment variables the keys are
  `Umbraco__CMS__Unattended__UnattendedUserPassword` and so on (`__` for `:`). On a developer
  machine use user-secrets, or see [From the template](#from-the-template) for the file the template
  writes. The rules for secrets in every
  environment are in the [`umbraco-configuration`](../../umbraco-configuration/SKILL.md) skill.

## From the template

`dotnet new umbraco` writes the unattended settings into `appsettings.Development.json` only when
`--friendly-name`, `--email` and `--password` are **all** given **and** there is a database
(`--development-database-type SQLite|LocalDB` or `--connection-string`). With any of them missing it
writes no `Unattended` section, silently. `--password` must still pass the password policy
above.

The template's `.gitignore` excludes the SQLite files under `umbraco/Data/` and
`appsettings.Local.json`, but **not** `appsettings.Development.json`, so the credentials there are
committed. Keep only a throwaway development password in it, or move the `Unattended` section to
`appsettings.Local.json`, which the template's `Program.cs` loads in Debug builds. Either way, every
developer's fresh clone installs itself into its own SQLite file.

## CI, tests and containers

- Supply everything through environment variables or secrets: connection string, provider name,
  `InstallUnattended` and the three user settings. Nothing else is needed to create a SQL Server
  database: the install does that itself (see the table above).
- Start from an empty database every run, or the install is skipped and the old data stays.
- Wait for the database to accept connections (a health check on the SQL Server container, or a
  retry loop) before starting Umbraco: the installer gives up after about 5 seconds.
- Wait for the install, then prove the login. Poll `GET /umbraco/management/api/v1/server/status`
  (anonymous) until it returns `{"serverStatus":"Run"}`; the log line `Unattended install
  completed.` marks the same point. Neither proves the admin can sign in: both also come back from
  a site whose password reset failed. So make the first test sign in to the backoffice as the
  configured user, and fail the job there rather than in an unrelated test.
- The template's `--add-docker` option adds a Dockerfile.

## Files Umbraco writes during install

From 17.3, when no `Umbraco:CMS:Imaging:HMACSecretKey` is configured, the unattended install
generates one and **writes it into `appsettings.json`**. In a tracked repo that leaves a modified
file holding a secret that is easy to commit; on a read-only filesystem the write fails and is
logged as an error while the install carries on. Where either matters, supply the key yourself
(a random 64-byte value, base64 encoded) as `Umbraco__CMS__Imaging__HMACSecretKey` from a secret
store. It must be in the process environment when Umbraco first boots: a value a CI step writes to
its runner's environment file only reaches *later* steps, not one started in the same step.

## Unattended upgrade

- **It is on by default in new projects.** The template's `appsettings.json` sets
  `UpgradeUnattended: true`, so deploying a new Umbraco package version migrates the database on
  the next boot with no prompt. Back up the database before deploying a package upgrade.
- **Package migrations** run unattended too, unless `PackageMigrationsUnattended` is `false`.
- **From 17.3 the migrations run in the background** after the web server starts. While they run,
  the front end and surface controllers return 503 with `Upgrading.cshtml`, the APIs return 503
  problem details, the liveness probe returns 200 and the readiness probe 503. Earlier versions
  migrate before the server listens. To customise that page, use the
  [`umbraco-custom-maintenance-page`](../../umbraco-custom-maintenance-page/SKILL.md) skill.
- **Load-balanced sites: is one shared config safe?** When the version being deployed is 17.5 or
  later, yes, and the migration lock is the reason to give: servers that all have
  `UpgradeUnattended` enabled coordinate, so one claims the lock in the database and migrates while
  the rest wait, and a claim older than `MigrationClaimTimeout` (default 2 hours) can be taken over
  if the leader died. Below 17.5, or to stay conservative, use the documented procedure: enable
  `UpgradeUnattended` on the main (SchedulingPublisher) server only, boot it, wait for the upgrade to
  finish (its readiness probe turns 200), then boot the subscriber servers. Server roles themselves
  are set up in the [`umbraco-configuration`](../../umbraco-configuration/SKILL.md) skill.

## Docs corrections (Umbraco 17)

| Docs snippet | Problem | Use instead |
|---|---|---|
| `"umbracoDbDSN_ProviderName": "System.Data.SqlClient"` (Unattended installs page) | The 17 template and its option default use `Microsoft.Data.SqlClient` | `Microsoft.Data.SqlClient` |
| `dotnet new umbraco ... --version 10.0.0` | The 17 template has no `--version` option; the command fails with exit code 127 | `-r Latest` or `-r LTS`, or an exact template version: see [new-project.md](new-project.md#which-umbraco-you-get) |
| `InstallMissingDatabase` (Global settings page) | Removed in Umbraco 16: setting it does nothing. A missing SQL Server database is created whatever its value | Nothing: see [When an unattended install runs](#when-an-unattended-install-runs) |
| `.ConfigureAppConfiguration(config => config.AddJsonFile("appsettings.Local.json", ...))` | The pre-`WebApplication` host builder; doesn't fit 17's `Program.cs` | Nothing to add: the 17 template already loads it; see [From the template](#from-the-template) |

## Done

Tell the user where each setting comes from (file, environment variable, secret), that the install
runs only against an empty database, and how to confirm it: the backoffice login with the
configured user. If the site could not be booted here, say the install was not verified.
