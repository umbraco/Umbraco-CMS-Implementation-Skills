# IIS

Run an Umbraco 17+ site under IIS: on Windows Server in production, or on a developer machine.
For containers use [docker.md](docker.md); for the load balancer's health check use
[health-probes.md](health-probes.md).

## Contents

- [Building blocks](#building-blocks-fetch-the-docs-before-implementing): the docs pages to fetch first
- [Prepare the server](#prepare-the-server): read before the first deployment to a machine
- [App pool and site](#app-pool-and-site): read when creating the site, or when editors are logged out after a recycle
- [Publish and web.config](#publish-and-webconfig): read when deploying, or when changing anything in `web.config`
- [Folder permissions](#folder-permissions): read when Umbraco can't write a file, or before going live
- [Environment variables and secrets](#environment-variables-and-secrets): read before putting a connection string anywhere
- [Local IIS for development](#local-iis-for-development): read when running the project from Visual Studio on local IIS
- [Troubleshooting](#troubleshooting): read when IIS returns an error code or the backoffice misbehaves
- [Docs corrections](#docs-corrections-umbraco-17): read before following a linked docs page
- [Done](#done): what to tell the user

## Building blocks (fetch the docs before implementing)

- **Hosting in IIS**: [Hosting Umbraco in IIS](https://docs.umbraco.com/umbraco-cms/17.latest/run-in-production/infrastructure-and-ops/server-setup/iis.md)
- **Permissions**: [File and folder permissions](https://docs.umbraco.com/umbraco-cms/17.latest/run-in-production/infrastructure-and-ops/server-setup/permissions.md)
- **Local IIS**: [Local IIS with Umbraco](https://docs.umbraco.com/umbraco-cms/17.latest/get-started/installation/iis.md)
- **ASP.NET Core on IIS** (Microsoft): [Hosting Bundle](https://learn.microsoft.com/aspnet/core/host-and-deploy/iis/hosting-bundle),
  [in-process hosting](https://learn.microsoft.com/aspnet/core/host-and-deploy/iis/in-process-hosting),
  [advanced configuration and Data Protection](https://learn.microsoft.com/aspnet/core/host-and-deploy/iis/advanced),
  [error reference](https://learn.microsoft.com/aspnet/core/host-and-deploy/azure-iis-errors-reference)

## Prepare the server

1. Enable the IIS role, then install the **.NET 10 Hosting Bundle** (the major in the project's
   `TargetFramework`). It contains the ASP.NET Core runtime and the ASP.NET Core Module. If the
   bundle went on before IIS, run its installer again and choose **Repair**.
2. Restart IIS from an elevated prompt: `net stop was /y`, then `net start w3svc`.

## App pool and site

- **One app pool per site, .NET CLR version "No Managed Code".** In-process hosting, the default,
  doesn't support two apps in one pool.
- **Identity.** The default `ApplicationPoolIdentity` runs as `IIS AppPool\<PoolName>`; that is the
  account the permissions below are granted to.
- **Data Protection keys.** Umbraco's backoffice sign-in is protected with ASP.NET Core Data
  Protection. Set the pool's **Load User Profile** to `True` (or provision the registry keys, as
  Microsoft's advanced configuration page describes). Without a persisted key ring, the keys live
  in memory and every recycle signs editors out and breaks open forms.
- **Bind HTTPS.** Over an `http` binding the backoffice login fails (`ID2083`; why:
  [docker.md](docker.md#https-behind-the-proxy)). Redirecting `http` to `https` and HSTS are
  [`umbraco-security`'s HTTPS reference](../../umbraco-security/references/https.md).
- **Cold starts.** IIS stops an idle pool after 20 minutes, and the next visitor waits for
  Umbraco to boot. For a production site set Start Mode `AlwaysRunning`, Idle Time-out `0` and the
  site's Preload Enabled `True` (needs the Application Initialization feature).
- **Hosting model.** In-process is the default and the fastest. Switch to out-of-process
  (`<AspNetCoreHostingModel>OutOfProcess</AspNetCoreHostingModel>` in the `.csproj`) only when the
  app must run in its own `dotnet` process behind IIS.

## Publish and web.config

- Publish a Release build: `dotnet publish -c Release -o <folder>`, a Visual Studio publish
  profile, or the pipeline's IIS deployment task. Point the site's physical path at the published
  folder.
- **The publish output has no `umbraco` folder.** Umbraco creates `umbraco/Data` and
  `umbraco/Logs` under the site root on first boot, so create the folder before the first start
  and grant it as in [Folder permissions](#folder-permissions).
- **Publish generates `web.config`** with the `aspNetCore` handler. To add IIS settings (removing
  WebDAV, request filtering, rewrite rules), put a `web.config` in the project root: publish keeps
  its elements and adds the handler. Never edit the deployed `web.config`, because the next
  publish overwrites it.

## Folder permissions

Grant the app pool identity **Modify** on the folders Umbraco writes to, relative to the site's
physical path, and **Read** on everything else. `IUSR` and `IIS_IUSRS` need Read only.

| Folder | Why |
|---|---|
| `umbraco` | `Data` (SQLite database, temp files, Examine indexes) and `Logs` |
| `wwwroot/media` | Media uploaded in the backoffice, unless media is in Blob storage |
| `App_Plugins`, `wwwroot/umbraco` | Written by packages |
| `Views`, `wwwroot/css`, `wwwroot/scripts` | Only when templates, stylesheets and scripts are edited in the backoffice |
| `appsettings*.json` | Only during the first install, which writes generated values; set them back to Read afterwards |

From an elevated prompt, for example:
`icacls "<SitePath>\umbraco" /grant "IIS AppPool\<PoolName>:(OI)(CI)M"`.

## Environment variables and secrets

Connection strings and other secrets go in environment variables on the IIS site, stored in the
machine's `applicationHost.config` rather than in the site's `web.config`, which the next publish
overwrites and which may end up in source control. Variables on the app
pool work too; pick one place per server:

1. IIS Manager > the site > **Configuration Editor**.
2. Section `system.webServer/aspNetCore`, From `ApplicationHost.config <location path='<SiteName>'>`.
3. Edit **environmentVariables**: add `ASPNETCORE_ENVIRONMENT` (`Production`) and, for example,
   `ConnectionStrings__umbracoDbDSN` with `ConnectionStrings__umbracoDbDSN_ProviderName`
   (`Microsoft.Data.SqlClient`). `__` replaces `:`, and a backslash is typed once
   (`SQL01\INSTANCE`), not JSON-escaped.
4. Apply, then recycle the pool.

Which settings to supply is [`umbraco-configuration`](../../umbraco-configuration/SKILL.md).

## Local IIS for development

- In the Visual Studio Installer, add **Development time IIS support** (ASP.NET and web
  development workload).
- Create the site with its physical path at the **project folder** (where the `.csproj` is), its
  own app pool, an HTTPS binding and a host name in the `hosts` file.
- Give `IIS_IUSRS` Read on the NuGet cache (`%UserProfile%\.nuget\packages`). Unpublished, the
  site serves some Umbraco files from there and otherwise throws `DirectoryNotFoundException`.
- Add an `IIS` profile to `Properties/launchSettings.json` (`"commandName": "IIS"`, the site's
  `https://` URL) and choose it in Visual Studio's run menu.

## Troubleshooting

| Symptom | Cause and fix |
|---|---|
| HTTP Error 500.19 | The Hosting Bundle is missing, or went on before IIS: install or repair it. Also check the identity can read the site folder |
| HTTP Error 500.30 or 500.31, the app doesn't start | Read the Windows Application event log, or run `dotnet <Site>.dll` from the site folder to see the exception. For a log, set `stdoutLogEnabled="true"` in the deployed `web.config` temporarily, make sure the identity can write to `logs`, and set it back |
| `Access to the path ... is denied`, or Umbraco can't create `umbraco/Data` | The identity lacks Modify: see [Folder permissions](#folder-permissions) |
| 405 when saving content (PUT or DELETE) | The WebDAV module or handler intercepts the request: remove both, as in [Docs corrections](#docs-corrections-umbraco-17), or uninstall the WebDAV Publishing feature |
| `ID2083: This server only accepts HTTPS requests` at the backoffice login | The request reached the app as HTTP: see [App pool and site](#app-pool-and-site) |
| Editors are signed out after each recycle or deployment | No persisted Data Protection key ring: Load User Profile, see [App pool and site](#app-pool-and-site) |

## Docs corrections (Umbraco 17)

| Docs say | Problem | Do instead |
|---|---|---|
| Hosting in IIS: add `<modules runAllManagedModulesForAllRequests="false"><remove name="WebDAVModule" /></modules>` to `web.config` | Only the module, with no enclosing element and no file to put it in: publish generates `web.config`, and the WebDAV **handler** also intercepts PUT | Add a `web.config` to the project root with `<system.webServer><modules><remove name="WebDAVModule" /></modules><handlers><remove name="WebDAV" /></handlers></system.webServer>` inside `<location path="." inheritInChildApplications="false">`; publish merges the `aspNetCore` handler into it |
| Lock access to the Umbraco folder | The `17.latest` URL returns "Page Not Found"; only the unversioned page exists | Use [`umbraco-security`'s hardening reference](../../umbraco-security/references/hardening.md), which also corrects that page's exemptions |
| Permissions table | Lists project folders; doesn't say `umbraco` is absent from the publish output | Create `umbraco` under the site root and grant it before the first start |

## Done

Tell the user which pool and identity the site runs under, and that the pool must not be shared
with another app (in-process hosting can't), which folders were granted Modify, where the secrets
live (the site's environment variables, not `web.config`, which the next publish overwrites),
whether Load User Profile is on, and what is still theirs to do (certificate and HTTPS binding, the load
balancer's health check). Don't say the site was deployed or tested unless you did it.
