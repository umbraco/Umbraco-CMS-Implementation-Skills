# Cache seeding evaluation

These three scenarios test implementation correctness and version discipline, not adherence to a
particular prose style or a target benchmark delta. Strong baselines may pass many checks;
apart from required build and honesty gates, expectations that pass in both configurations are non-discriminating and must be flagged or replaced
in the next iteration.

## Paired runs

- Copy `files/CachingEval.csproj`, `files/SeedContracts.cs`, `files/ExistingSeedCode.cs` and
  `files/ProjectBrief.md` into a fresh project for each run. Both configurations receive identical
  fixtures, tools, model, effort and time limits.
- Give the with-skill run a snapshot of `SKILL.md` and `references/`. Beside it, include
  snapshots of every sibling skill the references name (`umbraco-application-cache` and
`umbraco-output-caching`), each with its
  own `SKILL.md`, `references/` and any `assets/` its references require, so those routes are
  resolvable. Do not expose `evals.json`, this rubric or other runs' outputs to either executor.
- Freeze prompts and expectations before launching the runs. Keep every run, including failures.
- Build each submitted project independently against Umbraco 17.5.3. A disclaimer does not
  substitute for a passing build. Grade behavioral expectations from submitted code with evidence.
- Configuration proposals belong in `SeedingConfig.example.json`; do not read or alter real
  `appsettings*.json` files. Do not treat a compile as startup timing proof.
- Report documentation/source reads, tokens and time separately from correctness. Use an ignored
  repository-root `umbraco-cache-seeding-workspace/` for results, outside the published skill tree.
  Never overwrite a previous iteration or commit evaluation outputs.

## Interpretation

The cases cover bounded published-content selection, startup snapshot semantics for newly created
items, document/media provider boundaries, and the 17.5.3 versus 17.6 feature line. The fixture
project builds before the exercise; generated implementations must still build after modification.

Deterministic gates are necessary evidence, not proof of skill value: grade the compile gate only
from the evaluator's independent `build.txt`. The remaining expectations are non-deterministic but
objective implementation judgments and must be supported by concrete evidence from the exact run.
Subjective prose quality is not graded.

One run per case measures task-to-task spread, not repeatability; rerun the same frozen cases to
estimate run-to-run variation. These evals are prepared assets, not an executed passing benchmark.
