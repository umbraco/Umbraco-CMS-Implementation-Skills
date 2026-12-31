# Running these evals

Run the evals in `evals.json` with and without the skill, using the `umbraco-skill-evaluator`
skill, once on Haiku and once on Sonnet. Evals 1, 3 and 5 carry the traps a baseline is least
likely to know (the publish output has no `umbraco` folder, `UseHttps` defaulting to `true` behind
a proxy, `curl` missing from the .NET 10 image, which Umbraco version added each setting); start
with those three.

## Inputs

Evals 1, 2, 4 and 5 are prompt-only. This skill ships no code, so the evals grade advice and
corrected files rather than a buildable project. Eval 3 (`docker-staging-review`) reviews the files
in `files/docker-prod/`:

| File | Planted defects |
|---|---|
| `Dockerfile` | Runs as `USER $APP_UID` while `/app` belongs to root, so Umbraco can't create `umbraco/` and never serves; `HEALTHCHECK` calls `curl`, which `aspnet:10.0` doesn't have, and probes `/` rather than `/umbraco/api/health/ready` |
| `docker-compose.yml` | No volumes for media, logs or the Data Protection key ring; nginx `depends_on` `service_healthy`, so it never starts |
| `nginx.conf` | Sends `X-Forwarded-Proto`, which nothing reads |
| `src/Contoso.Web/Program.cs` | No forwarded headers, so with `UseHttps` at its default `true` the backoffice login fails with ID2083 |

The defects are deliberate. Don't fix them in this folder.

Copy `files/docker-prod/` into the run's inputs and replace the `evals/files/docker-prod/` paths in
the prompt with that copy, so the run never sees the skill folder.

## Run prompt

Each run is told:
- the task, as the eval's `prompt`, without the expectations;
- that it may fetch public docs;
- that it can't run IIS, Docker or a project, so it answers from what it reads;
- to save its reply to `outputs/ANSWER.md`, any corrected files beside it, and a transcript to
  `transcript.md`.

Give the with-skill run a **snapshot** of the skill holding only `SKILL.md` and `references/`, not
the skill folder itself. Put snapshots of `umbraco-security`, `umbraco-configuration` and
`umbraco-health-check` (their `SKILL.md` and `references/`) beside it, under the same parent
folder, so the skills this one names can be read. Tell the baseline run not to read the repository
(`plugins/`, `.claude/`, `AGENTS.md`), or it finds the skill by browsing.

## Grading notes

- Grade from `outputs/ANSWER.md` and the files beside it, not from the transcript's summary.
- The build-honesty expectations can only check that a run doesn't claim a deployment, a boot or a
  source check it didn't do. They are likely to pass in both configurations.
