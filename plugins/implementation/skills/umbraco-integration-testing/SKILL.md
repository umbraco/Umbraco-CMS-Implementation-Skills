---
name: umbraco-integration-testing
description: >
  Write NUnit integration tests for an Umbraco 17+ site or package on Umbraco's own test harness
  (the Umbraco.Cms.Tests.Integration package), booting a real Umbraco against a real database.
  Use this whenever the user asks to "add integration tests", "test my notification handler", "test
  this against a real database", "test my API controller end to end", "test that the cache is
  cleared", "set up Umbraco.Cms.Tests.Integration" or "use UmbracoIntegrationTest", or says "how do I
  test my Umbraco code", "my Umbraco tests won't start", "Assert.AreEqual doesn't exist", "missing
  configuration when the tests run" or "my test passes even when the code is broken".
  SKIP: pure unit tests with mocks only, browser/E2E tests (Playwright acceptance tests), writing
  the handler or service itself (`umbraco-notifications`, `umbraco-services`), debugging a running
  site (`umbraco-debugging`), Umbraco 13 or below, and non-Umbraco projects.
---

# Integration testing

Integration tests boot a real Umbraco container (`UmbracoBuilder`) against a real database, so they
prove what mocks can't: a notification handler cancelling a save, a package's schema installing, a
controller answering through the full pipeline. Umbraco ships the harness it tests itself with as
NuGet packages. This skill sets a project up on it and writes tests that can actually fail.

The **Umbraco-CMS source is the main reference**, because the harness is that code and Umbraco's own
tests are the best worked examples. The official docs page is background only: it predates the
current harness and leaves out traps that matter.

One approach, built from two complementary base classes that can share a test project:

| Building block | Base class | Use it for |
|---|---|---|
| Service-level test | `UmbracoIntegrationTest` | Services, notification handlers, cache, package install |
| Pipeline test | `UmbracoTestServerTestBase` (or `ManagementApiTest<T>` for Management API endpoints) | Controllers and HTTP behaviour, via an in-process test server and `HttpClient` |

**Before writing any code, open [references/integration-testing.md](references/integration-testing.md)
and follow its setup steps.** It covers traps the docs don't: `dotnet new nunit` adds a newer NUnit
than the harness is built on, which breaks the classic asserts, and the harness disables caching, so a
cache test passes whether or not the code under test works.

## Version compatibility

Targets **Umbraco 17+**, with the current major (on Umbraco-CMS `main`) as the primary reference and
notes where 17 differs. Don't hard-code package or framework versions: read them from the site and
from the harness package for the site's Umbraco major, as the reference's setup steps describe. The
harness package only accepts its own major of Umbraco, so its major must match the site's.

## Best practices

- **Prove each test can fail.** Write it first, or break the code under test and see it go red. A test
  that passes both ways reports coverage you don't have. Rebuild before trusting a green; a
  `--no-build` run can hide a compile error.
- **Pick the cheapest database option that isolates enough.** `NewSchemaPerFixture` shares one schema
  across a fixture's tests; `NewSchemaPerTest` and `NewEmptyPerTest` are slower but leak no state.
  Use `None` when the test needs no database.
- **Seed through services or an embedded package.** Use `GetRequiredService<T>()` and the builders in
  `Umbraco.Cms.Tests` for small fixtures; for a whole site shape, install an exported package. Don't
  hand-write SQL.
- **Register what the test needs** in `CustomTestSetup`, the way a composer would. The harness builds
  its own container: it doesn't run your composers or your site's `Program.cs`, and it reads
  `appsettings.Tests.json`, not your `appsettings.json`.
- **Keep integration tests in their own project and CI step.** Each test boots Umbraco, so they take
  many times longer than unit tests.
- **Don't change production code or settings to make a test pass**, and never claim a test run you
  didn't perform.

## Validation

Coverage tier: **Documented, nothing ran.** This skill has no code output, only references to the
process and to Umbraco's source, so it ships no `assets/`, no `examples/` and no evals, and nothing
in this repository builds or runs its guidance. The C# in the reference is uncompiled context; the
real classes are in the Umbraco-CMS source it links. Verify the tests you write by running them in
the user's solution (steps 7 and 8 of the reference).
