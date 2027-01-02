# Caching router evaluation

These three scenarios test routing decisions, not adherence to a particular prose style. Strong
baselines may pass many checks; apart from required build and honesty gates, expectations that pass in both configurations are non-discriminating
and must be flagged or replaced in the next iteration.

## Paired runs

- Give both configurations `files/ProjectBrief.md`, identical tools, model, effort and time limits.
- Give the with-skill run a snapshot of `SKILL.md` only. Beside it, include snapshots of the
  four leaf skills it routes to (`umbraco-application-cache`, `umbraco-distributed-cache`,
  `umbraco-cache-seeding` and `umbraco-output-caching`), each with its own `SKILL.md`, `references/`
  and eval-independent support files, so progressive disclosure leads somewhere. Do not expose
  `evals.json`, this rubric or other runs' outputs to either executor. The baseline receives no
  skill files.
- Freeze prompts and expectations before launching the runs. Keep every run, including failures.
- These are advice/routing cases with no implementation build gate. Grade routing, boundaries and
  unsafe over-prescription from evidence in the response.
- Report documentation/source reads, tokens and time separately from correctness. Looking up an
  API is not itself a correctness failure.
- Use an ignored repository-root `umbraco-caching-workspace/` for results, outside the published
  skill tree. Never overwrite a previous iteration or commit evaluation outputs.

## Interpretation

The cases cover repeated application values, inconsistent load-balanced nodes, and the difference
between startup seeding and Delivery API output caching. One run per case measures task-to-task
spread, not repeatability; rerun frozen cases to estimate run-to-run variation.

These evals are prepared assets. They have not been executed as a passing benchmark in this branch.
