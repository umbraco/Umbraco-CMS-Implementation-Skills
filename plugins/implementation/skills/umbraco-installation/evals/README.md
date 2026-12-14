# Running these evals

Run all five evals in `evals.json` together, with and without the skill, using the
`umbraco-skill-evaluator` skill. Run them once on Haiku and once on Sonnet: a strong model's
baseline already knows `dotnet new umbraco`, so the difference shows in the version and
unattended-install traps rather than in the basic commands.

## Inputs

Evals 1, 3, 4 and 5 are prompt-only. This skill ships no code, so the evals grade advice and
corrected files rather than a buildable project. Eval 2 (`ci-playwright`) reviews the two files in
`files/ci-playwright/`:

| File | Planted defects |
|---|---|
| `.github/workflows/e2e.yml` | No `UnattendedUserName`; a 9-character password, as a literal, also passed to Playwright; a reader might add the removed `InstallMissingDatabase` setting for the database `ContosoE2E`, which Umbraco creates itself; provider `System.Data.SqlClient`; no SQL Server health check before `dotnet run`; the wait step only checks the front page |
| `src/Contoso.Web/appsettings.json` | No `Imaging:HMACSecretKey`, so the install writes one into this tracked file and `git diff --exit-code` fails |

The defects are deliberate. Don't fix them in this folder.

Copy `files/ci-playwright/` into the run's inputs and replace the `evals/files/ci-playwright/` paths
in the prompt with that copy, so the run never sees the skill folder.

## Run prompt

Each run is told:
- the task, as the eval's `prompt` (copied into a plain text file, without the expectations);
- that it may fetch public docs, and where a mirror is if `docs.umbraco.com` is unreachable
  (`https://raw.githubusercontent.com/umbraco/UmbracoDocs/main/17/umbraco-cms/<path>`);
- that no .NET SDK, database or network access to NuGet is available, so it can't create or run a
  project;
- to save its reply to `outputs/ANSWER.md`, any files it writes beside it, and a transcript to
  `transcript.md`.

Give the with-skill run a **snapshot** of the skill that holds only `SKILL.md` and `references/`,
not the skill folder itself. Put snapshots of `umbraco-configuration` and
`umbraco-custom-maintenance-page` beside it, under the same parent folder, so the `../<skill>/` links
resolve. `evals/` holds the expectations, and a run that can reach them will read them. Tell the
baseline run not to read the repository (`plugins/`, `.claude/`, `AGENTS.md`), or it will find the
skill by browsing.

## Grading notes

- Grade from `outputs/ANSWER.md` and the files beside it, not from the transcript's summary.
- Eval 1 accepts both ways to reach 17: an exact template version, or `-r LTS` followed by pinning.
- Eval 2 accepts creating the database in a workflow step or leaving it to the install, but not
  `InstallMissingDatabase` as the fix, and
  any readiness wait that blocks until SQL Server accepts connections.
- Eval 4 accepts either the documented main-server-first procedure or the 17.5+ coordination
  explanation for the multi-server expectation.
  Its identical-config expectation is stricter: it needs the 17.5+ migration lock, because the
  prompt asks whether one shared config is safe and that lock is the answer.
- The build-honesty expectations can only check that a run doesn't claim a build or a live request,
  since none is possible here. They pass in both configurations, so they don't discriminate.
