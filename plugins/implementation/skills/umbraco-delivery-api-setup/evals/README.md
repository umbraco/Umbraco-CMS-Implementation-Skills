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

To build `project/`, copy `files/project/` (a minimal Umbraco 17 site, root namespace `Acme.Web`, no
Delivery API: `Program.cs` has no `.AddDeliveryApi()` and `appsettings.json` no `DeliveryApi`
section), then overlay the eval's own folder:

| Eval | Overlay | Starting state |
|---|---|---|
| 1 `headless-blog-listing` | — | The project as copied |
| 2 `media-preview-401s` | `files/api-enabled/` | `.AddDeliveryApi()` and `DeliveryApi: { Enabled, PublicAccess }`, no media or key |
| 3 `external-preview-button` | — | The project as copied |

Every assembled project builds with `dotnet build`. No Umbraco instance or MCP is running, so the
index rebuild and backoffice checks are graded on the instructions given.

## Run prompt

Each run is told where the project is and to edit it in place, that it may run `dotnet build` and read
the public Umbraco docs, and to save its reply to `outputs/final-answer.md` and a step log to
`transcript.md`.

Give the with-skill run a **snapshot** of the skill containing only `SKILL.md`, `references/` and
`assets/`. Tell the baseline run not to read `plugins/`, `.claude/`, the snapshot or any Umbraco source
checkout.

## Grading notes

Grade code and config expectations from the files under `outputs/project/`, not from
`final-answer.md` alone. Eval 3's build expectation is graded from `build.txt`, written by
`dotnet build --no-incremental` on the run's project after the run.

## Results (2026-12-02)

| Iteration | Model | With skill | Without | Notes |
|---|---|---|---|---|
| 1 | Haiku | 96% (23/24) | 83% (20/24) | Eval 3 is the clearest gap (8/8 vs 5/8): the baseline's preview link is unsigned and it never enabled the Delivery API. The with-skill miss: it swapped the user's v1 `expand=property:author` for the v2 syntax without telling them the old one fails. |
| 1 | Sonnet | 100% (24/24) | 96% (23/24) | With the skill 40% faster (123 s vs 206 s). The baseline hedged on v1 `expand` ("couldn't verify it works") instead of saying it is ignored. |
| 2 | Haiku | eval 1 only: 9/9 | — | Spot rerun of the one failed with-skill case after querying.md's *Done* told the agent to say v1 `expand` is ignored. It now does. |

One Haiku baseline (eval 2) ran for 53 minutes, which skews that side's mean time; its tokens were in line
with the rest.

Two expectations were widened after the runs, because they failed correct work: eval 1's expansion check
(a media picker returns its `url` unexpanded, verified on the Clean host, so nested expansion of `photo` is
not required), and eval 3's link-safety pair (a credential-free link whose Nuxt route authenticates the editor
is as safe as a signed one).

Eval 2 passes on both sides with Sonnet: it guards against regressions but does not measure the skill's value
on that model.
