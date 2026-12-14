# Running these evals

Run the three evals in `evals.json` together, with and without the skill, on Haiku and on Sonnet,
using the `umbraco-skill-evaluator` skill.

## Project fixture (every eval, both sides)

Each run gets its own sandbox:

```
<run>/outputs/
  Directory.Packages.props     # copy of the repo-root file, so the project restores and builds
  project/                     # the "user's project": the agent edits here, in place
```

`project/` is a copy of `files/project/`: a minimal Umbraco 17 site, root namespace `Acme.Web`, with
the Delivery API already on (`.AddDeliveryApi()` and `DeliveryApi: { Enabled, PublicAccess }`). All
three evals start from it unchanged. It builds with `dotnet build`. No Umbraco instance or MCP is
running, so index rebuilds and requests are graded on the instructions given.

## Run prompt

Each run is told where the project is and to edit it in place, that it may run `dotnet build` and read
the public Umbraco docs, and to save its reply to `outputs/final-answer.md` and a step log to
`transcript.md`.

Give the with-skill run a **snapshot** containing `SKILL.md`, `references/` and `assets/` of this skill
*and* of `umbraco-delivery-api-setup`, side by side, because `query-extensions.md` points into it. Tell
the baseline run not to read `plugins/`, `.claude/`, the snapshot or any Umbraco source checkout.

## Grading notes

Grade code expectations from the files under `outputs/project/`, not from `final-answer.md` alone.
Build expectations are graded from `build.txt`, written by `dotnet build --no-incremental` on the run's
project after the run.

## Results (2026-12-02)

| Iteration | Model | With skill | Without | Notes |
|---|---|---|---|---|
| 1 | Haiku | 100% (23/23) | 96% (22/23) | With the skill 1.8× faster (173 s vs 308 s) and 17% fewer tokens. The baseline's brand filter only parsed a JSON picker format, so a Multinode Treepicker's `umb://document/...` value indexed nothing: it builds and returns no items. |
| 1 | Sonnet | 100% (23/23) | 96% (22/23) | With the skill 2.2× faster (104 s vs 229 s) and 9% fewer tokens. The baseline's one miss (no `[VersionedDeliveryApiRoute]` on its endpoint) most likely still routes under the base class's `content` prefix (not run), so on Sonnet the two sides are effectively level on outcome. |

The prompts name each trap's symptom (unpublished changes going live, upper-case keys, member-protected
pages, disallowed types), and that was enough for the baselines to avoid them. These evals guard
against regressions and show the time saved; they do not yet show the skill changing the outcome on
Sonnet. A harder set would describe the goal only.

Eval 2's expectations were widened after the runs to accept an internal rewrite onto the built-in
`/content/item/{key}` endpoint (the Haiku baseline's solution), which inherits every check by design.
