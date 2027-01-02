---
name: umbraco-background-jobs
description: >
  Schedule background work in Umbraco 17+: backoffice-managed workflows with Umbraco
  Automate, or code-based recurring, on-demand and manual-only jobs using the CMS
  scheduling APIs. Use this whenever the user asks to "run something automatically",
  "do this every night", "clean up old data", "run a job every hour", "make editors
  press a button", "run now", "restart a job or timer", "manage jobs in the backoffice",
  "automate a task", or diagnose work that "never starts", "only runs after deploy",
  or "runs on the wrong server", including jobs that run twice. Clarifies operator
  controls and server topology before choosing a path. SKIP: content access without an
  UmbracoContext (umbraco-services),
  notification handlers without scheduling or automation (umbraco-notifications),
  general deployment configuration (umbraco-configuration), non-Umbraco projects, or
  Umbraco below 17.
---

# Background jobs

Choose how a team will operate its jobs, then use the official documentation for the
implementation. This skill supplies the decision and verification steps, not a second
copy of the scheduling APIs or the Automate manual.

| | A: Umbraco Automate | B: Built-in scheduling (default) |
|---|---|---|
| Reference | [approach-a-automate.md](references/approach-a-automate.md) | [approach-b-built-in.md](references/approach-b-built-in.md) |
| Best for | Requested automation workflows, backoffice-managed schedules and run controls | Developer-owned background code without a management UI |
| Dependency | Compatible `Umbraco.Automate` package | CMS scheduling APIs |
| Backoffice work | Required | None unless the project explicitly adds controls |

**Before writing code or changing the backoffice, open the chosen reference and fetch
its documentation.** The references distinguish replay from timer reset and manual-only
jobs from jobs that still run after startup. No implementation assets are bundled.

## How to decide

Use requirements already supplied. Otherwise ask: "Should this run automatically through
code, or do backoffice users need to run, reschedule, or manage it?" Recommend A for
explicit automation workflows or backoffice management; use B for code-only work.

"Restart" is ambiguous: establish whether it means run now, reset the next execution,
replay a finished run, or cancel and restart active work. Do not promise these are the
same operation. Programmatic triggering or resetting a timer alone does not require A.
If package installation or backoffice access is unavailable, explain the limitation and
ask before replacing requested operator controls with B.

## Version compatibility

Target Umbraco 17+. Read the project's resolved CMS version before selecting API examples
or a package. References start with the version-17 documentation; use the matching docs
for another supported major. A `17.latest` page can describe a later minor than the
installed CMS. Check the installed APIs and Automate package dependencies, not just the
major number. Do not upgrade the CMS to make an example fit without approval.

## Best practices

- Establish interval versus calendar/CRON timing and the intended timezone; do not treat
  an elapsed period as a wall-clock schedule or promise work runs while the app is stopped.
- Establish one-node versus all-node execution before adding side effects. Make retries
  and manual reruns safe; scheduling is not a guarantee of exactly-once business effects.
- Use `umbraco-services` for content access without a request and for dependency lifetimes;
  `umbraco-notifications` for job lifecycle handlers; `umbraco-composing` for registration
  beyond the scheduling example. Do not reproduce those skills here.
- Authorize any job-control endpoint and use a state-changing request, not a public GET.
  Keep destructive sample work out of verification; use an observable, harmless action.

## Validation

Both paths are **Documented**: no implementation code, `assets/`, or `examples/` projects
are shipped, and no runtime gate covers them. Documentation guidance is not proof that
anything ran. Use [`evals/evals.json`](evals/evals.json) with `umbraco-skill-evaluator`;
[evals/README.md](evals/README.md) describes fixtures and grading. Report only builds,
backoffice changes, source checks, and executions actually performed in that run.
