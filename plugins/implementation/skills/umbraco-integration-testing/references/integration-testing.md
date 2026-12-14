# Integration testing on Umbraco's test harness

Set up an NUnit project on `Umbraco.Cms.Tests.Integration` and write tests that boot a real Umbraco.
The harness is the code Umbraco tests itself with, so the **Umbraco-CMS source is the reference**:
read the harness classes and copy the shape of Umbraco's own tests. Links below point at `main` (the
current major); where Umbraco 17 differs, the 17 behaviour is noted with a `v17/dev` link.

Use this for behaviour that needs a real container and database. For logic you can isolate with
mocks, a plain unit test is faster; for browser behaviour, use an E2E tool instead.

## Contents

- [Sources](#sources-read-before-implementing): read first, to find the harness class or Umbraco test
  to copy for what you're testing.
- [Steps](#steps): read when creating the test project or writing a test; the setup traps are here.
- [False greens: caching](#false-greens-caching): read when the test involves caching, cache
  refreshers or cache invalidation.
- [Umbraco 17 differences](#umbraco-17-differences): read when the site is on Umbraco 17.
- [Docs corrections](#docs-corrections): read when following the official docs page or its snippets.
- [Done](#done): read before reporting back to the user.

## Sources (read before implementing)

**Harness** (in the NuGet packages `Umbraco.Cms.Tests.Integration` and `Umbraco.Cms.Tests`):
- [`UmbracoIntegrationTest`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/Testing/UmbracoIntegrationTest.cs):
  base class for service-level tests. Extension points: `CustomTestSetup(IUmbracoBuilder)`,
  `ConfigureTestServices(IServiceCollection)`, `GetRequiredService<T>()`.
- [`UmbracoIntegrationTestWithContent`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/Testing/UmbracoIntegrationTestWithContent.cs):
  the same, with a small content tree already seeded.
- [`UmbracoTestServerTestBase`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/TestServerTest/UmbracoTestServerTestBase.cs):
  boots an in-process test server. `Client` is an `HttpClient` aimed at it; `GetManagementApiUrl<T>()`
  builds a Management API URL from a controller action; `CustomMvcSetup`, `CustomTestAuthSetup` and
  `CustomTestSetup` are the extension points.
- [`ManagementApiTest<T>`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/ManagementApi/ManagementApiTest.cs):
  a test-server base for Management API endpoints, with helpers that authenticate as a back-office
  user. [`AllCultureControllerTests`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/ManagementApi/Policies/AllCultureControllerTests.cs)
  is the current version of the docs' controller example.
- [`UmbracoTestAttribute`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Common/Testing/UmbracoTestAttribute.cs)
  and [`UmbracoTestOptions`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Common/Testing/UmbracoTestOptions.cs):
  `Database` (`None`, `NewEmptyPerFixture`, `NewEmptyPerTest`, `NewSchemaPerFixture`,
  `NewSchemaPerTest`), plus `Mapper`, `WithApplication`, `Boot` and `Logger`.
- [`Builders/`](https://github.com/umbraco/Umbraco-CMS/tree/main/tests/Umbraco.Tests.Common/Builders):
  fluent builders (`ContentTypeBuilder`, `ContentBuilder`, `UserBuilder`, ...) for seeding.
- [`GlobalSetupTeardown`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/GlobalSetupTeardown.cs)
  and [`appsettings.Tests.json`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/appsettings.Tests.json):
  reads `appsettings.Tests.json`, then the optional `appsettings.Tests.Local.json`.
  `Tests:Database:DatabaseType` defaults to `SQLite`.
- [`tests/Umbraco.Tests.Integration/CLAUDE.md`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/CLAUDE.md):
  Umbraco's own notes on harness defaults that cause false greens. Summarised, with a correction,
  under [False greens: caching](#false-greens-caching).

**Worked examples in Umbraco's own tests:**
- Notification handler registered in `CustomTestSetup`:
  [`ContentServiceNotificationWithCacheTests`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/Umbraco.Infrastructure/Services/ContentServiceNotificationWithCacheTests.cs)
- Seeding from an embedded package:
  [`DomainAndUrlsTests`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/Umbraco.Web.BackOffice/UrlAndDomains/DomainAndUrlsTests.cs)
  with its [`package.xml`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/Umbraco.Web.BackOffice/UrlAndDomains/package.xml)
- Front-end pipeline through the test server:
  [`SurfaceControllerTests`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/Umbraco.Web.Website/Routing/SurfaceControllerTests.cs)
- Real cache and cache refreshers:
  [`RuntimeCacheTests`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/Umbraco.Core/Cache/RuntimeCacheTests.cs),
  [`ContentTypeEditingServiceTests`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/Umbraco.Core/Services/ContentTypeEditingServiceTests.cs)

**Background:** the official docs page,
[Integration Testing](https://docs.umbraco.com/umbraco-cms/develop-with-umbraco/testing-and-debugging/integration-testing.md)
([17](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/testing-and-debugging/integration-testing.md),
[18](https://docs.umbraco.com/umbraco-cms/18.latest/develop-with-umbraco/testing-and-debugging/integration-testing.md)).
It explains the concepts, but the page is the same for every current major and predates the current
harness. Where it and the source disagree, follow the source; see [Docs corrections](#docs-corrections).

## Steps

1. **Discover the project.** Find the site's Umbraco version (its `Umbraco.Cms` package reference) and
   target framework. The harness package must have the **same major** as the site; it only accepts its
   own major of Umbraco. Check the target framework that version of `Umbraco.Cms.Tests.Integration`
   declares on NuGet; a newer major can need a newer .NET SDK than the site's machine has.
2. **Create the project.** Put it beside the site, not inside it:
   ```bash
   dotnet new nunit -n <SiteName>.Tests.Integration
   dotnet add <SiteName>.Tests.Integration package Umbraco.Cms.Tests.Integration --version <site's Umbraco version>
   ```
   Set the project's `TargetFramework` to the one the harness targets. Add a project reference to the
   site or package under test.
3. **Align NUnit with the harness.** The harness brings NUnit in through `Umbraco.Cms.Tests`, but
   `dotnet new nunit` adds its own, newer NUnit reference, which wins. Find the version the harness
   depends on in the `Umbraco.Cms.Tests` package's dependencies on NuGet (or in
   `tests/Directory.Packages.props` on the matching Umbraco-CMS branch), then set the direct `NUnit`
   reference to that version or remove it. Leave the
   test adapter and `Microsoft.NET.Test.Sdk` as the template added them unless restore fails.
4. **Add config.** The package adds `appsettings.Tests.json`. Make sure it, and an
   `appsettings.Tests.Local.json` if you add one for local overrides, are copied to the output
   directory (`CopyToOutputDirectory` set to `PreserveNewest` or `Always`). Keep the default `SQLite`;
   `LocalDb` only works on Windows and is only needed for SQL Server-specific behaviour.
5. **Add the global setup.** One class, with **no namespace**, wrapping the harness's
   `GlobalSetupTeardown`, which itself has no namespace so it applies to the whole assembly:
   ```csharp
   [SetUpFixture]
   public class CustomGlobalSetupTeardown
   {
       private static GlobalSetupTeardown _setupTearDown;

       [OneTimeSetUp]
       public void SetUp()
       {
           _setupTearDown = new GlobalSetupTeardown();
           _setupTearDown.SetUp();
       }

       [OneTimeTearDown]
       public void TearDown() => _setupTearDown.TearDown();
   }
   ```
   A `[SetUpFixture]` inside a namespace only runs for tests in that namespace, so the configuration is
   never read for the others.
6. **Write the tests.** Derive from the base class that matches the building block, set
   `[UmbracoTest(Database = ...)]`, register what the code under test needs in `CustomTestSetup`
   (handlers with `builder.AddNotificationHandler<TNotification, THandler>()`, services with
   `builder.Services`), and seed through services, builders or an embedded package:
   - **Embedded package:** export a package from a site that has the shape you need, put the XML next to
     the test class, set its build action to `EmbeddedResource`, and in `[SetUp]` call
     `PackageMigrationResource.GetEmbeddedPackageDataManifest(GetType())` and pass the result to
     `IPackagingService.InstallCompiledPackageData`.
   - **Keep `[SetUp]` synchronous** when it creates an Umbraco context (`EnsureUmbracoContext()` in
     `DomainAndUrlsTests`). The context lives in an `AsyncLocal`, and changes made inside an awaited
     task don't flow back to the test method.
   - **Cache behaviour:** apply [False greens: caching](#false-greens-caching) first.
7. **Prove the tests can fail.** Break the code under test (or write the test before the fix), see the
   test go red, restore it. Construct inputs so the broken and fixed behaviour give visibly different
   results; a default sort order can make a broken path produce the right answer by chance.
8. **Run them.** `dotnet test <project>` after a fresh build. Don't report a result from
   `--no-build` or cached output, and don't report a run that didn't happen.

## False greens: caching

`UmbracoIntegrationTest` is set up for isolation and speed, not cache fidelity. Three defaults make a
cache test pass whether or not the code under test works. When the test involves repository caching,
cache invalidation or a `*DistributedCacheNotificationHandler`, override them in `CustomTestSetup`:

1. **Caching is off.** The harness builds Umbraco with `AppCaches.NoCache`. Register a real
   `AppCaches` (pattern: `RuntimeCacheTests`, and the snippet in Umbraco's
   [`CLAUDE.md`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/CLAUDE.md)).
2. **Cache refreshers never run.** The harness registers a no-op `IServerMessenger`, so
   `DistributedCache.Refresh*` does nothing. Register a messenger that delivers locally and
   synchronously. **Write your own:** the one Umbraco's `CLAUDE.md` points at,
   `ContentEventsTests.LocalServerMessenger`, is `internal`, so a project consuming the NuGet package
   can't use it. Copy its shape from
   [`ContentEventsTests.cs`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/Umbraco.Infrastructure/Services/ContentEventsTests.cs):
   a `ServerMessengerBase` subclass constructed with `distributedEnabled: false`, with empty
   `SendMessages`, `Sync` and `DeliverRemote` overrides.
3. **Cache notification handlers aren't registered.** The real app wires the
   `*DistributedCacheNotificationHandler` set; the harness doesn't. Register the one under test with
   `builder.AddNotificationHandler<...>()` (pattern: `ContentTypeEditingServiceTests`).

With these defaults left in place, a cache test can't fail, so it proves nothing. Step 7 is how you
know you've overridden them.

## Umbraco 17 differences

Compared with [`main`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/Testing/UmbracoIntegrationTest.cs),
the [17 harness](https://github.com/umbraco/Umbraco-CMS/blob/v17/dev/tests/Umbraco.Tests.Integration/Testing/UmbracoIntegrationTest.cs):
- adds Examine to the container by default; `main` doesn't, so register it yourself there if the code
  under test searches;
- doesn't force ModelsBuilder's `ModelsMode` to `Nothing`, which `main` does for every test;
- has a synchronous `TearDownAsync()`; on `main` it's `async Task`, so an override must match the
  version you build against;
- doesn't reset the friendly published-content extensions between tests.

Read the `v17/dev` copy of any other harness class before relying on a member seen on `main`.

## Docs corrections

Where you apply one of these corrections, tell the user it comes from this skill, not from a check
you ran.

| Docs | Problem | Use instead |
|---|---|---|
| "These examples are for Umbraco 14", and a packages link to one branch | Page is the same for every current major | The harness source for the site's major |
| `dotnet new nunit`, then `dotnet add package` | The template's NUnit reference overrides the harness's older NUnit; the docs' `Assert.AreEqual` (classic asserts) doesn't compile on the newer one | Step 3 |
| The `//Create project` block, tagged `csharp` | It's shell commands | Step 2 |
| `UmbracoTestServerTestBase` controller example | Umbraco's own Management API tests use `ManagementApiTest<T>`, which handles authentication | `AllCultureControllerTests` |
| No mention of caching | Harness defaults make cache tests false-green | [False greens: caching](#false-greens-caching) |
| Umbraco's `CLAUDE.md`: register `ContentEventsTests.LocalServerMessenger` | `internal`, not usable from the NuGet package | Your own `ServerMessengerBase` subclass |

## Done

Tell the user:

- **Where the test project is and how to run it** (`dotnet test <project>`), and that it belongs in
  its own CI step, because every test boots Umbraco and is slow.
- **Which behaviour each test proves, and how you proved it can fail.** A test never seen red may pass
  whether or not the code works.
- **The harness major must move with the site.** When they upgrade Umbraco, upgrade
  `Umbraco.Cms.Tests.Integration` to the same major; it only accepts its own major of Umbraco.
- **Keep NUnit aligned with the harness.** If a tool or template adds a newer NUnit later, the classic
  asserts stop compiling.
- **Keep the global setup class outside any namespace**, even if a style rule complains, or the
  harness configuration isn't read.
- **For cache tests, the harness overrides are what make the test meaningful.** Removing them makes
  the test pass whatever the code does.
- **What you couldn't verify.** If you didn't build or run the tests, say so plainly instead of
  implying they pass.
