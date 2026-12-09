# Running these evals

Run the three evals in `evals.json` together, with and without the skill, on Haiku and on Sonnet,
using the `umbraco-skill-evaluator` skill.

## Fixture (every eval, both sides)

Each run gets its own sandbox, assembled from the eval's `files` in order (later folders overwrite
earlier ones):

```
<run>/outputs/
  Directory.Packages.props     # copy of the repo-root file, so both projects restore and build
  project/                     # files/project/ (+ files/troubleshooting/project/ for eval 3)
  worker/                      # files/worker/ (+ files/troubleshooting/worker/ for eval 3); evals 2 and 3
```

- `project/` is a minimal Umbraco 17 site, root namespace `Acme.Web`, with the Delivery API on.
- `worker/` is a .NET worker service (`Acme.PartnerSync`) with a stub `PartnerSyncWorker`.
- Eval 3's overlay turns on `ClientCredentialsFlow` in the site and gives the worker a token cache
  and sync loop with three planted faults: the `Authentication` header, a fixed one-hour token
  lifetime, and (on the server) the missing index rebuild. Its client id is correctly prefixed.

Both projects build with `dotnet build`. No Umbraco instance is running, so restarts, index rebuilds
and requests are graded on the instructions given.

## Run prompt

Each run is told where the projects are and to edit them in place, that it may run `dotnet build`
and read the public Umbraco docs, and to save its reply to `outputs/final-answer.md` and a step log
to `transcript.md`.

Give the with-skill run a **snapshot** of this skill's `SKILL.md`, `references/` and `assets/`. The
references link to `umbraco-security-external-logins` only for external providers, which no eval
needs. Tell the baseline run not to read `plugins/`, `.claude/`, the snapshot or any Umbraco source
checkout.

## Grading notes

Grade code expectations from the files under `outputs/project/` and `outputs/worker/`, not from
`final-answer.md` alone. Build expectations are graded from `build.txt`, written by
`dotnet build --no-incremental` on each project after the run.

## Results (iteration 1, Umbraco 17.5.3)

| Model | With skill | Without skill | Time with / without |
|---|---|---|---|
| Haiku | 100% (22/22) | 74% (16/22) | 114 s / 173 s |
| Sonnet | 100% (22/22) | 86% (19/22) | 70 s / 183 s |

Every project built with 0 errors on both sides. What the baselines missed:

- **Token lifetime** (4 of 6 baselines): kept or wrote a one-hour lifetime, or used `expires_in`
  without saying Umbraco's tokens last `Global:TimeOut / 4`.
- **Plain http** (2 of 2 server-to-server baselines): left the worker on `http://localhost:5000`,
  which the token endpoint refuses while `Global:UseHttps` is true.
- **Client id prefix** (Haiku): sent the configured `ClientId` without `umbraco-member-`.
- **Index rebuild** (Haiku, server-to-server): never mentioned.
- **Client settings** (Haiku, sign-in): no `response_type=code` or S256 in the handover.

Three expectations were widened after the runs because valid answers failed them: the localhost
callback may sit in `appsettings.Development.json`; the API member's `ClientSecret` may be left out of
`appsettings.json` when it comes from the environment; and the login page may be a custom controller
using `IMemberSignInManager` instead of `UmbLoginController`.
