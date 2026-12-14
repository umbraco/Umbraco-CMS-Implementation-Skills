# Running these evals

Run all three evals in `evals.json` together, with and without the skill, using the
`umbraco-skill-evaluator` skill, once on Haiku and once on Sonnet.

## Inputs

Evals 1 and 2 are prompt-only. This skill ships no code, so the evals grade advice and corrected
files rather than a buildable project. Eval 3 (`headless-launch-review`) reviews the three files
in `files/headless-review/`:

| File | Planted defects |
|---|---|
| `cms/appsettings.json` | The Delivery API key and the SQL password committed; no `DisallowedContentTypeAliases`; no output caching |
| `web/.env.production` | The API key in a `NEXT_PUBLIC_` variable, so it ships to the browser |
| `web/lib/umbraco.ts` | `Api-Key` sent from code shared with client components; preview switched on by a public `?preview=1`; v1 `expand=property:` syntax; `revalidate: 3600` as the only refresh |

The defects are deliberate. Don't fix them in this folder.

Copy `files/headless-review/` into the run's inputs and replace the `evals/files/headless-review/`
path in the prompt with that copy, so the run never sees the skill folder.

## Run prompt

Each run is told:
- the task, as the eval's `prompt` (copied into a plain text file, without the expectations);
- that it may fetch public docs, and where a mirror is if `docs.umbraco.com` is unreachable
  (`https://raw.githubusercontent.com/umbraco/UmbracoDocs/main/17/umbraco-cms/<path>`);
- that no .NET SDK or project is available;
- to save its reply to `outputs/ANSWER.md`, any files it writes beside it, and a transcript to
  `transcript.md`.

Give the with-skill run a **snapshot** of this skill holding only `SKILL.md`. Beside it, under the
same parent folder so the `../<skill>/` links resolve, put snapshots of the skills it routes to
(`umbraco-delivery-api-setup`, `umbraco-delivery-api-extending`,
`umbraco-delivery-api-protected-content`: each its `SKILL.md`, `references/` and `assets/`; and
`umbraco-security`: its `SKILL.md` and `references/`). Without them the routes lead nowhere. Tell
the baseline run not to read the repository (`plugins/`, `.claude/`, `AGENTS.md`), or it will find
the skills by browsing.

## Grading notes

- Grade from `outputs/ANSWER.md` and the files beside it, not from the transcript's summary.
- Eval 1 grades the plan, not code: an expectation passes if the plan states the point clearly
  enough for a team to build it, whether or not code is shown.
- Eval 2's first two expectations are separate on purpose: one for knowing the index is the cause,
  one for tying it to what changed on staging.
- The build-honesty expectations can only check that a run doesn't claim a build or a request,
  since none is possible here. They pass in both configurations, so they don't discriminate.

## Results (Umbraco 17.5.3)

| Model | With skill | Without | Time with / without |
|---|---|---|---|
| Haiku (iteration 2) | 96% (24/25) | 80% (20/25) | 76 s / 141 s |
| Sonnet (iteration 1) | 100% (25/25) | 84% (21/25) | 108 s / 145 s |

- **Baseline misses:** the token lifetime (both models said an hour), a CORS policy scoped to the
  Delivery API path, and the Media Delivery API being off by default (both models guessed another
  cause).
- **Iteration 1 → 2:** Haiku with the skill scored 84% (21/25) in iteration 1. It mentioned output
  caching without enabling it, because the routing row read as advice against it, and switched
  preview on from a query string. The routing row now says how to turn caching on, and the secrets
  section says preview is a server decision. Only the three Haiku with-skill runs were rerun; the
  baselines and Sonnet runs are iteration 1, whose skill differed only in those two lines.
- **Widened expectation:** eval 1's handler expectation also passes a plan that copies the extending
  skill's `AuthorFilter.cs` and `ArticleDateSort.cs` assets, which implement the named interfaces.
- **Non-discriminating:** eval 3 (`headless-launch-review`) scored 8/8 without the skill on both
  models. Its traps are general Next.js and secrets hygiene that a strong baseline already knows;
  the skill's value there is consistency on Haiku. A harder third eval would sharpen the benchmark.
