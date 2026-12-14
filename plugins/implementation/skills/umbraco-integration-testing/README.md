# umbraco-integration-testing

Helps an agent set up an NUnit project on Umbraco's own test harness (`Umbraco.Cms.Tests.Integration`)
and write integration tests for an Umbraco 17+ site or package: service-level tests on
`UmbracoIntegrationTest`, and HTTP tests through the in-process test server.

Agents read [`SKILL.md`](SKILL.md) and [`references/integration-testing.md`](references/integration-testing.md);
this file is for people.

## Sources

The **Umbraco-CMS source** (`main`, with notes where Umbraco 17 differs) is the main reference: the
harness classes, Umbraco's own integration tests, and Umbraco's
[`tests/Umbraco.Tests.Integration/CLAUDE.md`](https://github.com/umbraco/Umbraco-CMS/blob/main/tests/Umbraco.Tests.Integration/CLAUDE.md).
The official [Integration Testing](https://docs.umbraco.com/umbraco-cms/develop-with-umbraco/testing-and-debugging/integration-testing)
docs page is background only. It is the same for every current major, still describes itself as
written for Umbraco 14, and misses several of the traps below.

The skill hard-codes no package or framework versions. It tells the agent where to read them (the
site's own references, the harness packages on NuGet, Umbraco-CMS `tests/Directory.Packages.props`),
so it doesn't go stale when Umbraco moves.

## How it's validated

**Documented tier.** This skill is a deliberate exception to the repo's "at least one Asserted
approach" rule: it ships no `assets/` and no `examples/`, so the `dotnet test` gate doesn't cover it.
What it produces is a test project in the user's solution, not code that runs inside the reference
Umbraco instances.

**No evals.** The evals were removed because the skill has no code output, only references to the
process and to Umbraco's source. That is a second deliberate exception to the repo rules, which
expect `evals/evals.json` in every skill.

The facts in the reference were checked against the Umbraco-CMS source and NuGet package metadata,
not by building a project.

## Traps it covers

Each links to where the reference handles it.

1. **`dotnet new nunit` breaks the docs' asserts.** The template adds a newer NUnit than the harness
   is built on, it overrides the harness's version, and the newer one has no `Assert.AreEqual`.
   ([Steps](references/integration-testing.md#steps), step 3)
2. **Wrong harness major or SDK.** The harness only accepts its own Umbraco major, and a newer major
   can target a newer .NET than the machine has. ([Steps](references/integration-testing.md#steps), step 1)
3. **Global setup that never runs.** A `[SetUpFixture]` inside a namespace only applies to that
   namespace, so the harness configuration is never read for other tests.
   ([Steps](references/integration-testing.md#steps), step 5)
4. **Test config not copied to output.** `appsettings.Tests*.json` has to be in the output directory.
   ([Steps](references/integration-testing.md#steps), step 4)
5. **LocalDb on Linux or macOS.** The default database is SQLite; LocalDb is Windows-only.
   ([Steps](references/integration-testing.md#steps), step 4)
6. **Cache tests that can't fail.** The harness turns caching off, swaps in a no-op server messenger
   and skips the distributed cache notification handlers.
   ([False greens: caching](references/integration-testing.md#false-greens-caching))
7. **A fix you can't use.** Umbraco's own `CLAUDE.md` suggests `LocalServerMessenger`, which is
   `internal` to the harness; package consumers have to write their own.
   ([False greens: caching](references/integration-testing.md#false-greens-caching))
8. **Async `[SetUp]` that loses the Umbraco context.** The context lives in an `AsyncLocal`.
   ([Steps](references/integration-testing.md#steps), step 6)
9. **Trusting a green.** A test never seen failing, or a `--no-build` run, proves nothing.
   ([Steps](references/integration-testing.md#steps), steps 7 and 8)
10. **Harness differences between majors.** Examine registration, ModelsBuilder mode and
    `TearDownAsync` differ between Umbraco 17 and `main`.
    ([Umbraco 17 differences](references/integration-testing.md#umbraco-17-differences))
11. **The docs page is out of date.** Same text for every major, and a controller example that
    Umbraco's own tests have moved on from.
    ([Docs corrections](references/integration-testing.md#docs-corrections))

## Not covered

- Pure unit tests with mocks, and browser/E2E (Playwright) tests.
- Umbraco 13 and below.
- Running the harness on SQL Server or LocalDb beyond pointing at the setting.
