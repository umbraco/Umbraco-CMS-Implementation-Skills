# Background Jobs Skill Continuation Plan

## Primary Goal

Finish issue [#74](https://github.com/umbraco/Umbraco-CMS-Implementation-Skills/issues/74)
by improving the owner's existing `umbraco-background-jobs` draft, not replacing it.
An agent should turn a newcomer request into the appropriate scheduling workflow,
use the installed version's real APIs, and distinguish requesting a run from
observing its completion.

- Branch: `feature/74-scheduling`.
- Checkout: `Forked-Umbraco-CMS-Implementation-Skills/` in the workspace.
- Order: implement this plan before #71 and the combined #72/#73 plan.
- Starting main revision: `fd7e7cc`; the existing branch was fast-forwarded to it.
- Status: planning complete; no scheduling files restored or authored in this pass.
- Publishing: local commits are authorized; no push, PR, merge, or remote update.

## Existing Work And Preservation

The feature branch had no unique commits. The useful work is in the original stash:

```text
e1b99b742f2ad4e27172a15cf59938c068012488
```

Keep that stash and the recovery snapshot
`36e9e2273ff6c0e74e346e1b5acd9f3d52ea8d69`. Stash ordinals can change;
use the object IDs when recovering work. Do not pop either stash.

The original stash includes an old `AGENTS.md`, README, and adjacent skills.
Do not restore them wholesale: main has since split content modelling into its
own marketplace. Recover only the background-jobs directory, then reapply useful
adjacent routing changes against today's files.

An existing sibling `umbraco-background-jobs-workspace/` contains evaluation
artifacts. Its report records SWE-2.1, 100% with-skill versus 95% without-skill,
and 21 of 22 assertions passing in both configurations. This is historical
evidence, not a fresh run or runtime proof. Preserve it and start a new iteration.
A strong baseline is legitimate; do not manufacture failures to obtain a delta.

## Architecture And Scope

Keep the draft's thin entry point and two references:

1. Built-in scheduling is the default for developer-owned recurring or manual jobs.
2. Umbraco Automate is optional when operators need backoffice workflows,
   schedules, run history, and supported run controls.

These are two approaches, not a reason to create more scheduling skills. The
Automate path is retained from the owner's draft; it is not an automatic package
installation or a requirement for an ordinary recurring C# task.

Keep `umbraco-services` responsible for request-independent content access and
lifetimes, `umbraco-composing` for general registration, and
`umbraco-notifications` for notification handling without scheduling.

Default deliverable: documentation-led guidance with no implementation assets,
coverage tier **Documented**. Builds of evaluation-generated projects must be
reported separately from reference-host coverage of shipped assets. If a concrete
docs defect requires a maintained implementation asset, record the scope change
and add its example and deterministic gate before claiming asset coverage.

## Sources And Version Checks

Read the full relevant `.md` page, including truncated sections. These official
pages returned HTTP 200 during planning:

- [CMS scheduling](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/scheduling.md).
- [Automate installation](https://docs.umbraco.com/umbraco-automate/17.latest/getting-started/installation.md).
- [Automate triggers](https://docs.umbraco.com/umbraco-automate/17.latest/concepts/triggers.md).
- [Automate run controls](https://docs.umbraco.com/umbraco-automate/17.latest/backoffice/runs.md).

The repository pins Umbraco **17.5.3** in root `Directory.Packages.props`.
The presence and contracts of these APIs were also inspected in the official
`release-17.5.3` source:

- [RecurringBackgroundJobBase](https://github.com/umbraco/Umbraco-CMS/blob/release-17.5.3/src/Umbraco.Infrastructure/BackgroundJobs/RecurringBackgroundJobBase.cs).
- [IRecurringBackgroundJobTrigger](https://github.com/umbraco/Umbraco-CMS/blob/release-17.5.3/src/Umbraco.Infrastructure/BackgroundJobs/IRecurringBackgroundJobTrigger.cs).

Source inspection is not compilation. Verify the complete generated solution,
namespaces, registration, and overloads during implementation. Do not extrapolate
every feature to all 17.x installations or all Automate package versions.

## Files

Recover and update:

- `plugins/implementation/skills/umbraco-background-jobs/SKILL.md`.
- `plugins/implementation/skills/umbraco-background-jobs/references/approach-a-automate.md`.
- `plugins/implementation/skills/umbraco-background-jobs/references/approach-b-built-in.md`.
- `plugins/implementation/skills/umbraco-background-jobs/evals/README.md`.
- `plugins/implementation/skills/umbraco-background-jobs/evals/evals.json`.
- `plugins/implementation/skills/umbraco-background-jobs/evals/files/mcp/cms-only.md`.

Add evaluation inputs, not production assets:

- `plugins/implementation/skills/umbraco-background-jobs/evals/files/SchedulingEval.csproj`.
- `plugins/implementation/skills/umbraco-background-jobs/evals/files/ProjectBrief.md`.
- `plugins/implementation/skills/umbraco-background-jobs/evals/files/JobContracts.cs`.
- `plugins/implementation/skills/umbraco-background-jobs/evals/files/ExistingJobs.cs`.

Reapply only necessary pointers in the existing `umbraco-services/SKILL.md` and
`umbraco-notifications/SKILL.md`. Update README discovery tables and regenerate
the repository `AGENTS.md` skills index; do not restore either file from the stash.

## Task 1: Recover And Audit The Draft

- [ ] Re-read repository `AGENTS.md`, `umbraco-skill-author`,
  `umbraco-skill-evaluator`, and relevant authoring references.
- [ ] Verify the current branch and worktree, and inspect any new local changes.
- [ ] Recover only the skill directory using the original stash object:

```powershell
git -c core.longpaths=true restore --source=e1b99b742f2ad4e27172a15cf59938c068012488 --worktree -- plugins/implementation/skills/umbraco-background-jobs
```

- [ ] Review the recovered diff without applying the stash's repository-wide files.
- [ ] Compare both references with the installed CMS and selected Automate version.
- [ ] Record what is reused, corrected, and still unverified in this plan.

## Task 2: Tighten Routing And Implementation Guidance

- [ ] Write a third-person description under 1024 characters that recognizes
  "do this every night", "run it now", "it starts twice", "never starts",
  "only when I press a button", and "let editors manage it".
- [ ] Exclude ordinary content-publish notifications, browser timers, scheduled
  content publication without custom work, and non-Umbraco tasks.
- [ ] Require reading the chosen reference and official docs before implementation.
- [ ] Explain `Period`, startup `Delay`, ignored execution, runtime readiness,
  server roles, cancellation, registration, and singleton/scoped boundaries.
- [ ] Cover trigger opt-in and manual-only jobs. Both the recurrence and startup
  delay matter; an infinite period alone must not promise no startup execution.
- [ ] Separate trigger acceptance, completion, preserving the schedule, resetting
  it, replacing a tick, and a custom next delay. Verify time origins from source;
  do not casually promise a full interval after completion.
- [ ] Explain why two backoffice nodes both assigned `SchedulingPublisher` need
  more than ordinary role filtering; use the documented distributed-job mechanism
  where appropriate, without promising exactly-once business effects.
- [ ] Keep manually callable operations authenticated and authorized. Do not copy
  a minimal documentation controller into a public, unauthenticated run endpoint.
- [ ] On Automate, check compatibility, installation state, workspace/service
  account permissions, publication, trigger support, and available controls.
- [ ] Distinguish Run now from Replay, Resume, Suspend, and Terminate according to
  the selected package version. Do not invent reset or cancellation APIs.
- [ ] Treat CMS-only MCP as CMS-only. Give accurate backoffice steps when Automate
  operations are unavailable; never claim to have configured or run an automation.
- [ ] Explain package installation/migrations before any execution; do not apply
  them to an existing site as part of authoring or evaluation.

## Task 3: Create Three Newcomer-Style Evaluations

Freeze the following user-facing prompts and objective expectations before runs.
Supply realistic project inputs; keep API names and the answer key out of prompts.

### Case 1: Editors Own The Schedule

> Every weekday morning our editors need a report prepared. They also want to
> start it early sometimes and see whether it worked, without asking a developer
> to redeploy. We are new to Umbraco. What should we set up on this site?

Inputs: CMS/package version brief and the existing CMS-only MCP inventory.
Expected output is a feasible setup and verification checklist, not fabricated
code or claimed backoffice changes.

Assert that the answer checks compatibility and package state, chooses an
operator-managed solution when justified, uses real published-trigger/run
controls, explains migration impact, and respects the provided tool inventory.
Do not require a specific prose order or treat a documentation fetch as failure.

### Case 2: Developer-Owned Supplier Import

> This site needs to collect supplier updates every twenty minutes. Support also
> needs a way to start a collection early, and then leave a fresh gap before the
> next automatic one. We do not need a new backoffice screen. Please finish the
> attached project and show us how to check it.

Inputs: buildable project, fake asynchronous supplier client, cancellation-aware
contracts, and an existing internal support endpoint.

Assert that the submitted project builds against the pinned CMS, registers the
job, handles startup and cancellation, implements the requested next-run behavior
with a real API, preserves endpoint authorization, and does not equate an accepted
trigger with a completed import. Do not accept a disclaimer instead of a build.

### Case 3: Two Servers And An Unexpected Startup Run

> We added another backoffice server and the supplier update now happens twice.
> There is also a repair task that should only run when support asks, but it runs
> after deployment by itself. Both tasks are in the attached files. Can you fix
> them and explain what we should check?

Inputs: two existing jobs and a topology brief explicitly stating that both
backoffice nodes are `SchedulingPublisher`. No protected configuration files.

Assert that the answer addresses the actual topology rather than assuming one
elected publisher, fixes automatic execution of the separate manual-only job,
retains valid registration and cancellation, and states remaining distributed
execution/idempotency limitations. Build the submission; do not claim a real
two-server run from a code review or simulated test.

Also review description boundaries manually: an ordinary publish notification
belongs to notifications, retrieving content inside a job belongs to services,
and a member's login problem must not load scheduling.

## Task 4: Evaluate And Validate Honestly

- [ ] Invoke the `.NET` project-editing guidance before creating the fixture
  `.csproj`. Keep it standalone, buildable, pinned, and free of real credentials.
- [ ] Use SWE for authoring, execution, grading, and review, honoring the workspace
  preference without modifying shared authoring skills to encode it.
- [ ] The installed CLI exposes `--model` and SWE-2.1 models including
  `swe-2-1-medium`; verify availability again at execution. Use the same resolved
  model, effort, tools, fixtures, and budget in both configurations.
- [ ] Give executors only the prompt and project/tool inputs; the with-skill side
  additionally gets the skill and references. Hide rubrics and other outputs.
- [ ] Run each frozen case with and without the skill, retain failures, and grade
  observable output and public tool evidence. Start with one paired run per case;
  report the sample-size limit instead of calling it repeatability evidence.
- [ ] Preserve the old workspace. Use a new iteration and keep all evaluation
  outputs outside the published skill tree.
- [ ] Report correctness separately from time, measured tokens, and docs reads.
  Inspect shared passes and weak assertions without demanding baseline failures.
- [ ] Update the evaluation README and validation paragraph to the actual files
  and tier. Do not claim that guidance evaluation proves runtime execution.

Run from the branch checkout after authoring:

```powershell
node scripts/validate-skills.mjs
node scripts/validate-skills.mjs --write-index
node scripts/validate-skills.mjs --check-index
node scripts/check-skill-frontmatter.mjs
node scripts/check-skill-links.mjs
node scripts/check-skill-docs.mjs
node scripts/generate-examples.mjs --lint
git -c core.longpaths=true diff --check
```

If implementation assets are introduced, follow `umbraco-reference-instance`:
add the projected example, compile it, and run the relevant deterministic gate.
Do not add shared host wiring or claim an Asserted tier without that work.
The current privacy rules prohibit database connections; runtime checks that
boot a database-backed site need a specific permitted disposable-site exception.
Until then, report those checks as not run, not passed.

## Done And Local Handoff

- [ ] Draft recovered selectively; both stash objects remain recoverable.
- [ ] Description and all three scenarios cover newcomer language and boundaries.
- [ ] Every API/control claim has a version-appropriate source.
- [ ] Repository checks and evaluation results are reported with real evidence.
- [ ] Manual consistency check covers assets, examples, validation tier, and README.
- [ ] Check the branch before each commit, stage only intended files, use no
  `Co-Authored-By` trailer, and keep all commits local.
- [ ] Leave a reviewable local result on this branch; do not push or open a PR.
