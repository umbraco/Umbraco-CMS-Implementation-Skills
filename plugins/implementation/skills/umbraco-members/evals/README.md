# Members evaluations

These three scenarios test newcomer implementation decisions. The skill ships no implementation
assets, so there is no reference-host runtime gate. The project fixture is evaluation input only:
an executor may modify it, and the evaluator builds each submitted copy independently. A passing
fixture build is evidence about generated code in that run, not runtime coverage of shipped skill
assets.

## Fixture

`files/MemberEval.csproj`, `MemberContracts.cs`, `ExistingMemberCode.cs`,
`ExistingPartials.cshtml` and `ProjectBrief.md` form a small Umbraco 17.5.3 class-library input
with fake application boundaries. The compilable C# fixture was assembled in a temporary directory
and built successfully with `dotnet build` (0 warnings, 0 errors) before these evals were committed.
A separate temporary recovery proof using the documented `IMemberManager` reset methods also
compiled; it was not shipped as a production asset. Do not fix the planted behavior in `files/`;
each run receives a copy.

The current project deliberately leaves these decisions open to the executor:

- account forms are hand-written posts to nonexistent endpoints and include a privileged group field;
- the group handler assigns `Premium` rather than the intended ordinary reader group;
- the handbook endpoint accepts a client-supplied member ID;
- no password-recovery implementation exists;
- no Public Access content tree, real member or mail server exists.

## Running and grading

Use `umbraco-skill-evaluator` for isolated with-skill and baseline runs. Snapshot only `SKILL.md`,
`references/` and any sibling skills explicitly needed for routing; do not expose `evals/`, this
README, grading notes, or other runs. Give both sides identical fixtures, tools, documentation
access, model, effort, budget and safety constraints. The workspace preference is SWE; record the
exact resolved model and use it consistently.

Build every submitted implementation project independently with `dotnet build --no-incremental`.
Because the fixture uses the plain .NET SDK, this compile gate covers C# only; `.cshtml` syntax and
rendering are explicitly unchecked rather than passed. Grade behavioral outcomes and observable
evidence rather than required phrases. Correct alternatives are acceptable when they preserve the
same security behavior. Strong baselines may pass many checks; do not manufacture failures.
Apart from required build and honesty gates, expectations that pass in both configurations are non-discriminating and should be flagged or
replaced in the next iteration.
Report correctness separately from measured time/tokens and source reads.

Deterministic gates are necessary evidence, not proof of skill value: grade the compile gate only
from the evaluator's independent `build.txt`. The remaining expectations are non-deterministic but
objective implementation judgments and must be supported by concrete evidence from the exact run.
Subjective prose quality is not graded.

Do not send real email, query a database, create real members, boot a database-backed site or claim
live access-control evidence for these assessments. Compile evidence does not prove token expiry,
email delivery, Public Access redirects or group persistence. Keep evaluation outputs in a new
iteration outside the published skill tree and preserve prior runs.
