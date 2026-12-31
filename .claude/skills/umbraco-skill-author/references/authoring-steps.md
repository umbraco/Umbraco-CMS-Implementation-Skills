# Authoring steps

Follow these in order when building a new skill.

## Step 1 — Clarify scope

Pin down before writing anything (ask if ambiguous):

- **The task** the skill automates, phrased as user goals (these become trigger phrases). If it
  came from a project-board card, read the neighbouring cards too. Their topics become the
  description's **SKIP** lines, so two skills don't compete for the same request. Cards often link
  an old, unversioned docs page; use the `17.latest/…/<page>.md` equivalent.
- **Right repo** — content modelling (document types, element types, data types, compositions)
  belongs in the separate Umbraco CMS Content Modelling Skills repo, not in `implementation`.
- **One approach or several?** An official-docs way *and* a custom/code way → plan a decision table
  and one reference file per approach. **Two is the maximum**, a hard rule, not a style preference:
  the runtime gate runs [one host per approach kind](runtime-validation.md#two-hosts-split-by-artefact-type).
- **Complementary building blocks are not approaches.** A toolkit skill (`umbraco-templating`:
  template, partial, view component, hijacked controller, surface controller) routes between parts
  that work *together* and can share one `examples/` project. Deployment scenarios that share one
  example (umbraco-configuration's profiles) are not approaches either. Only competing
  implementations of the *same* feature count towards the two-approach cap.
- **Router or one skill?** A router (`umbraco-security`) earns its place when it sends work to
  three or more sibling skills. With only one or two children, write one skill whose `references/`
  split the topic, one file per task: a router in front of one or two skills is an extra hop and a
  second description competing for the same request.
- **Map the card onto existing skills first.** Search `plugins/*/skills/*/references/` for each
  topic the card lists. A topic another skill already owns becomes a SKIP line and a routing link,
  not a new skill. Issue #66 proposed a router and four children; `umbraco-configuration` and
  `umbraco-security` already owned two of them, which left one skill (`umbraco-hosting`).
- **Version compatibility** — target Umbraco version and any "introduced in vX" APIs. Check what
  "latest" resolves to **today**: read the NuGet index
  (`https://api.nuget.org/v3-flatcontainer/<package-id-in-lowercase>/index.json`) or run
  `dotnet package search <Package> --exact-match`. The newest major can already be past the repo's
  target (`Umbraco.Templates` gave 18 while this repo targeted 17), so "install the latest" can
  install a version the skill was never written for. Never hard-code a version the agent should look
  up; tell it how to find the newest release in the target major.
- **Backoffice vs file-based** — needs the Umbraco Developer MCP / manual backoffice steps, or pure
  `.cs`/`.cshtml`? This drives the MCP→manual→fallback guidance.

## Step 2 — Scaffold the folder

Lay it out as in [`skill-template.md`](../templates/skill-template.md#folder).

## Step 3 — Write SKILL.md (keep it thin — it routes)

**Frontmatter**
- `name:` kebab-case, matches the folder.
- `description:` must contain both **trigger phrases** (real user wordings) AND explicit **SKIP**
  conditions (e.g. "non-Umbraco projects or Umbraco < 17"). This is what makes the skill fire at
  the right time — treat it as the most important line in the file.
- Trigger phrases include how a newcomer, or someone mid-failure, would put it, not only the docs'
  terms: "stuck on the installer" and "can't log in after an automated install" as well as
  "unattended install" (open issues #46 and #79).
- Name each topic once. Listing the topics in the what-it-does half and again in the use-when half
  adds no trigger and is what pushes a description past 1024 characters.
- Leave headroom: aim for about 950 characters. A description at 1008 to 1023 broke CI on the first
  review edit. Keep the words "Use this whenever": `validate-skills.mjs` warns when it finds no
  "when to use" cue, and "Use it whenever" doesn't count.
- Point the neighbours back. Add the new skill to the SKIP line, and any router table, of each
  existing skill whose triggers overlap, and list those edits under *Changes outside the skill*.
  Check each neighbour's description length first: one already near 1024 characters
  (`umbraco-common-pitfalls` sat at 1010) takes the pointer in its reference body or routing
  table instead.

**Body (in this order)**
1. One-paragraph intro.
2. **Decision table** if there's more than one approach (Reference | Source | Backoffice work |
   caching | best-for …), then a short "How to decide" with a default and the MCP→manual→fallback
   order. Directly under the table, add a bold line telling the agent to **open the reference and
   start from its asset before writing any code**, naming one or two of the traps it covers.
3. **Version compatibility.**
4. **Best practices** — domain guidance, not just restated code.
5. **Validation** — a pointer to `evals/evals.json`.

**Provenance.** Don't write "checked against Umbraco 17.8.2 source" into SKILL.md or a reference.
Agents repeat a line like that as their own verification; an eval run did. Record what was checked
in the PR (Step 9). If the skill must say it, attribute it to the skill ("this skill's guidance was
checked against …; run the check yourself before claiming it").
A *Docs corrections* table is provenance too: agents pass its rows on as docs checks they made. In
`umbraco-hosting`, Haiku reported a docs page as a 404 without fetching it. Add one line under the
SKILL.md routing table: "When you pass a correction on, say it comes from this skill."

**Router rows for topics no skill owns yet** say how to do the thing, then the caveat. A caveat
alone reads as advice against it: `umbraco-content-delivery-api`'s output-caching row first said
only "off by default; rarely why content is stale", and Haiku left caching off when the user asked
for it. Naming the settings fixed it.

## Step 4 — Write references/<approach>.md (one per approach)

- Open with "When to choose this approach" and cross-link the alternative.
- A single-approach skill whose topic splits into tasks (new project, unattended install, nightly
  builds) gets one reference per **task** instead, from the task skeleton in
  [`skill-template.md`](../templates/skill-template.md). Each `## Contents` entry says when to read
  that section ("read when the wizard still appears").
- List the documented **building blocks** with `.md` doc links (or a sibling skill, by name). Fetch
  each one at `17.latest`: a page can 404 there while its unversioned URL still serves
  (`lock-access-to-umbraco-folder`).
- Explain each trap in one place and link to it from everywhere else. A review of `umbraco-hosting`
  found one default (`UseHttps`) explained seven times across three files.
- Instruct: **fetch the docs before implementing** where the code isn't verbatim in `assets/`.
- Add a **Docs corrections (Umbraco <version>)** table (docs snippet | problem | use instead) for
  every snippet on the linked pages that a build or the gate disproved. Leave the section out when
  there are none.
- When every path reads a shared reference (`access-rules.md` in
  `umbraco-delivery-api-protected-content`), put a correction that applies to more than one path
  there. A row in one path's reference never reaches the other: the docs' wrong header name was
  first corrected only in the sign-in reference, out of the server-to-server path's reach.
- Give the step sequence: discover project context → write files (with placeholder substitution) →
  build/verify → "Done" summary for the user.
- **Name in *Done* every rule the user must hear, with its reason.** Weaker models build their
  closing summary from *Done*, not from the body. `umbraco-hosting`'s IIS reference said "one app
  pool per site" in the body, and Haiku still never told the user the pool can't be shared. Once
  *Done* named the rule and its reason, the IIS eval went from 6/9 to 9/9.

## Step 5 — assets/ (only if code is needed)

- Code templates with `<Placeholder>` tokens (`<Namespace>`, `<filterAlias>`, …).
- Mark optional/removable lines with a comment.
- The template code itself already follows the best-practices section.
- The placeholder lint only sees string literals and `namespace` lines. For identifiers such as a
  controller named after a Document Type alias, use a concrete example name (`ProductPageController`)
  and tell the agent in the reference to rename it.
- Assets are projected **flat, by file name**. A file that installs to a nested path gets a flattened
  name (`RelatedPages.Default.cshtml`) and a first-line comment giving its real install path
  (`Views/Shared/Components/RelatedPages/Default.cshtml`).
- **Razor assets:**
  - type every view with `@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage<T>`, never a bare
    `@model T`. A bare `@model` fails to compile (CS1061) in any project whose `_ViewImports.cshtml`
    declares a non-generic base page, which many real projects do.
  - wrap generic calls in `@(...)`, e.g. `@(Model.Value<string>("alias"))`. Razor reads a bare
    `@Model.Value<T>(...)` as an HTML tag.
- Markdown templates (a requirements page, a report) are assets too, but they are documents, not code: they
  carry `<Placeholder>` tokens and are never compiled. Name any optional row in the reference file
  that describes the format rather than with a comment, which would break a markdown table.

## Step 6 — Draft evals/evals.json

- Realistic, multi-step prompts (see `umbraco-skill-evaluator` for what makes a good prompt).
- One prompt per meaningful scenario: each approach, plus edge cases (headless, MCP-absent, …).
- `expectations[]` are **objective, checkable assertions** — not "the output is good".
- Include a **build-honesty** expectation. If the skill ships views, how to verify depends on
  `Umbraco:CMS:ModelsBuilder:ModelsMode`:
  - **`Nothing` or `SourceCode*`:** build with `dotnet build -p:RazorCompileOnBuild=true`. The
    stock Umbraco csproj sets `RazorCompileOnBuild=false`, so a plain build never compiles a view
    and passes when they're broken.
  - **`InMemoryAuto` (the default):** that build fails with CS0246 on a healthy site, because the
    generated models exist only at runtime. Verify with a plain build and a request to a page that
    renders the view.

  The skill itself should tell the agent the same, including never changing `ModelsMode` or
  rewriting views to make the Razor build pass.

  Build honesty covers claimed source and docs checks too: the agent must not say it verified
  something against the Umbraco source or docs that it didn't read in that run, including by
  repeating a provenance line from the skill.
- Write expectations as **outcomes, not one implementation**. If there are two valid fixes (a
  `[NonAction]` override or a template-named action; renaming the method or `[ActionName]`), accept
  both, or the grader fails correct work.
- Check the feature is **wired in** and **takes effect**, not only written: a widget that is never
  invoked on the page, or a partial that is never rendered, should fail an expectation. The same
  goes for config and workflow fixes: assert the setting reaches the process that needs it, not that
  the key is present. Seen: a CI step that writes an env var to `$GITHUB_ENV` and boots the app in
  the same step. `$GITHUB_ENV` applies only to later steps, so that boot never saw it.
- Fixture files with planted defects need an `evals/README.md`: the defects per file, "don't fix
  them here", how to isolate the runs (snapshot the skill *and* the sibling skills it names,
  including any sibling `assets/` their references point at: an
  `umbraco-querying` run found `umbraco-configuration`'s `production.json` missing) and grading
  notes. `umbraco-installation` and `umbraco-hosting` are worked
  examples. Check every defect expectation fails on the unfixed fixture: `umbraco-hosting`'s first
  fixture already probed `/ready`, so "probes `/ready`" passed on both sides.
- Build traps from what you found in the source and the compiler, not from what the docs already
  say. A trap the docs state, Sonnet's baseline usually knows: `umbraco-querying`'s partial-class
  eval scored 7/7 without the skill on Sonnet, while its source-only traps separated both models.
  General hygiene traps are no better: `umbraco-content-delivery-api`'s launch review planted a
  committed API key and a `NEXT_PUBLIC_` key, and both models scored 8/8 without the skill.
- Check each expectation's premise on a running instance before the runs. One built on a wrong
  assumption fails correct work on both sides: `umbraco-delivery-api-setup` first required a nested
  `expand` for an image that the API returns without one.
- How to run the evals so they measure anything (models, project fixture, isolation) is in
  `umbraco-skill-evaluator`.
- See the schema in [`skill-template.md`](../templates/skill-template.md), and `umbraco-sitemap`'s
  `evals/evals.json` for a worked example.

## Step 7 — Add it to the runtime gate (if it ships code in `assets/`)

Compiling the skill's own code and asserting its HTTP behaviour catches what evals can't: APIs that
no longer exist, and output that never renders. Full detail — the `examples/<approach>/` layout, how
`.generate.json` substitutes placeholders, and how to write a fixture that can actually fail — is in
[`runtime-validation.md`](runtime-validation.md).

A config-only or backoffice-only approach is NOT automatically exempt any more. If it can be expressed
as a `package.xml` (Document Types, templates, content) plus a template file, it can ship those as
assets and be asserted on the starter-kit-free host — that's how umbraco-sitemap's Approach B is
gated. Configuration the hosts cannot boot at all (Production mode, load balancing, a cloud platform)
is gated as **Bound** instead — see that section of runtime-validation.md. Skip the gate only when
the approach ships no code at all, and then say so explicitly rather
than leaving it ambiguous, so nobody assumes coverage that isn't there.

**Documented-only skills.** A skill with no `assets/`, or markdown assets only, ships no code: no
`examples/` project, tier **Documented** throughout. The conditions for that are in the
[conformance checklist](conformance-checklist.md).

**Verifying a Documented skill by hand.** No gate runs, so check each claim the skill makes before
the PR:

- **Unpack the shipped package**, not the docs' account of it. A `.nupkg` is a zip at
  `https://api.nuget.org/v3-flatcontainer/<id>/<version>/<id>.<version>.nupkg` (lowercase id); for
  `Umbraco.Templates` read `template.json`, `.gitignore` and `Program.cs`.
- **Run templates in an isolated hive**, so your own installed templates neither interfere nor change:
  `dotnet new install <Package>::<version> --debug:custom-hive <dir>`, then pass the same
  `--debug:custom-hive <dir>` to every `dotnet new` call.
- **Boot a throwaway SQLite project** for any runtime claim (`node scripts/boot-check.mjs <project>`).
- **Compile the docs' snippets** before filling a *Docs corrections* table. Put each snippet in its
  own Razor view (or a class library, for C#) in a scratch project on the pinned `Umbraco.Cms`, with
  `RazorCompileOnBuild=true` and ModelsMode `Nothing`, so each error names one snippet. That found
  seven broken snippets for `umbraco-querying` in one build. A snippet that compiles can still throw:
  `OrderBy(x => x.GetProperty("title"))` fails at runtime, so read the type it orders by.
- **Send the request for any HTTP claim**: a status code, what a query returns, what a setting changes
  on the wire. Boot the reference instance (`umbraco-reference-instance`) and send it; in curl, pass
  `-g`, or `[` and `]` in a query string are read as a URL range. For when an API arrived, grep the XML
  docs each package version ships (`~/.nuget/packages/umbraco.cms.core/<version>/lib/*/Umbraco.Core.xml`).
  For `umbraco-delivery-api-setup` this disproved three claims: a preview request without a key
  returns 401 (the docs say drafts are left out), `dotnet new umbraco` adds `AddDeliveryApi()` only
  with `-da`, and `IUrlProvider.GetPreviewUrlAsync` arrived in 17.0, not 16.
- **Reproduce "switched on without a rebuild" traps on a fresh install.** The reference instances
  keep their Examine indexes between boots, so a trap that only shows before the first rebuild can't
  be seen there: `umbraco-delivery-api-protected-content`'s probe for empty queries after enabling
  member authorization found the index already carrying the new fields. Use a fresh install: a
  throwaway project, or `boot-check.mjs` with `--seed-sql`. If you can't, note in the PR that the
  claim rests on the source, and keep that note out of the skill (see *Provenance*).
- **Read the source at the release tag** (`release-<version>` in `umbraco/Umbraco-CMS`), not `main`.
  A sparse clone gives you the tree to search:
  `git clone --depth 1 --branch release-<version> --filter=blob:none --sparse https://github.com/umbraco/Umbraco-CMS.git`,
  then `git sparse-checkout set src templates`.
- **Check the defaults a docs example leaves out.** For each setting the example doesn't set, read
  its default in the options class at the release tag. `UseHttps` defaults to `true`, so every
  plain-HTTP container in the Docker docs fails the backoffice login with `ID2083`; nothing on those
  pages says so. Do the same for a method's optional arguments: what does null or the default do?
  `ITagQuery` with no culture returns invariant tags only, not every language; `umbraco-querying`
  first said the opposite until a reviewer and the source caught it.
- **Check container claims in the image**, not in the docs: `docker run --rm --entrypoint sh <image>
  -c 'command -v curl'`, then build and boot the Dockerfile the skill recommends. `aspnet:10.0` has no
  `curl`, which breaks the docs' health check.
- **In Claude Code's sandbox** `dotnet new --debug:custom-hive` aborts (EPERM creating a mutex under
  `/tmp/.dotnet/shm`), Docker can't reach its socket, `node --test` can't bind a port and
  `raw.githubusercontent.com` is refused. Run those outside the sandbox, with absolute paths, because
  `$TMPDIR` differs inside and outside it.

List which claims you checked, and how, in the PR body, not in the skill (see *Provenance* in Step 3).

## Step 8 — Audit and hand off

- From the repo root, run `node scripts/validate-skills.mjs` (frontmatter, spec compliance),
  `node scripts/generate-examples.mjs --lint` (placeholders), `node scripts/check-skill-links.mjs`
  (links and anchors), `node scripts/check-skill-frontmatter.mjs`
  (description length, eval file references) and, for an implementation skill,
  `node scripts/check-skill-docs.mjs` (a docs link, and `## Contents` on references over 100 lines).
- Self-audit against the [conformance checklist](conformance-checklist.md).
- Hand off to `umbraco-skill-evaluator` to prove value against a baseline; iterate from results.
- If a generic trimming pass follows (`skill-tighten`), tell its reviewer which structures the house
  requires: the bold open-the-reference line that names traps, `## Contents`, *Building blocks*,
  *Docs corrections*, *Done* and the Validation tier. Otherwise it flags the trap line as a duplicate
  of the *Docs corrections* row. Name optional sections as optional and tell it never to ask for a
  section to be added: a brief that listed Troubleshooting among the required ones got a finding
  asking for a new Troubleshooting section, which grows the skill instead of trimming it. A brief to
  paste into its prompt is in [`reviewer-house-rules.md`](reviewer-house-rules.md).

## Step 9 — Ship

- Run `node scripts/validate-skills.mjs --write-index` so `AGENTS.md` lists the skill, then
  `--check-index`, which is what CI runs.
- Add the skill's row to the README's *Available skills* table.
- Run the whole gate once more on the final commit (both hosts). After a rebase onto `main`, run it
  again, plus the validators: `main` may have changed the tooling underneath you.
- Run commands from the repo root, not from inside a skill folder. Claude Code leaves an empty
  `.claude/.cc-writes` folder in whatever directory it works in. Inside `plugins/*/skills/` that
  folder fails `validate-skills.mjs` as a skill with no SKILL.md. Delete any you find with `rmdir`.
- Open the PR the way earlier skill PRs did:
  - a plain title, `Add <skill-name> skill`;
  - a body with Summary, How it is validated (tier plus local results for both hosts; for a
    Documented skill, the claims checked by hand and how), Changes outside the skill (flag any edit
    to a shared host or tooling for review), Evals (a table per model), and Not covered;
  - no plugin version bump.
