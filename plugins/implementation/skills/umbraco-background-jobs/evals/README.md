# Background-jobs evaluations

These three scenarios test newcomer decisions and implementation correctness. The skill
ships no implementation assets, so there is no reference-host runtime gate. The project
fixture is evaluation input only: an executor may modify it, and the evaluator builds
each submitted copy independently. A passing fixture build is evidence about generated
code in that run, not runtime coverage of shipped skill assets.

## Fixture

`files/SchedulingEval.csproj`, `JobContracts.cs`, `ExistingJobs.cs` and
`ProjectBrief.md` form a small Umbraco 17.5.3 class library with fake application
boundaries. The fixture was assembled in a temporary directory and built successfully
with `dotnet build` (0 warnings, 0 errors) before these evals were committed. Do not
fix the planted behavior in `files/`; each run receives a copy.

The current project code deliberately leaves these decisions open to the executor:

- supplier imports are eligible on every server role;
- asynchronous work drops the host cancellation token;
- a manual supplier run does not control the next automatic execution;
- the repair job disables recurrence but not the automatic startup delay;
- no composer or other registration is supplied.

`files/mcp/cms-only.md` is a synthetic capability inventory, not evidence from a live
server. It deliberately provides CMS operations but no Automate operations.

## Running and grading

Use `umbraco-skill-evaluator` for isolated with-skill and baseline runs. Snapshot only
`SKILL.md`, `references/` and any sibling skills explicitly needed for routing; do not
expose `evals/`, this README, grading notes, or other runs. Give both sides identical
fixtures, tools, documentation access, model, effort, budget and safety constraints.
The workspace preference is SWE; record the exact resolved model and use it consistently.

Build every submitted implementation project independently with `dotnet build --no-incremental`.
Grade behavioral outcomes and observable evidence rather than required phrases. Correct
alternatives are acceptable when they satisfy the same documented behavior. Strong baselines may pass many
checks; do not manufacture failures or treat a documentation fetch as a correctness problem.
Apart from required build and honesty gates, expectations that pass in both configurations are non-discriminating and should be flagged or
replaced in the next iteration. Report correctness separately from measured time/tokens and source
reads.

Deterministic gates are necessary evidence, not proof of skill value: grade compile gates only
from the evaluator's independent `build.txt`. The remaining expectations are non-deterministic but
objective implementation or routing judgments and must be supported by concrete evidence from the
exact run. Subjective prose quality is not graded.

Do not install packages, boot a database-backed site, apply migrations, contact live
services, or claim real cluster behavior for these assessments. Simulated or reviewed
multi-node behavior is not proof of a live distributed deployment. Keep evaluation
outputs in a new iteration outside the published skill tree and preserve prior runs.
