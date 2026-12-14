---
name: umbraco-installation
description: >
  Install Umbraco 17+ and create a new project: requirements, the Umbraco.Templates `dotnet new
  umbraco` template and its options, choosing Latest or LTS, Visual Studio, VS Code, Rider, macOS
  and Linux, and unattended install and upgrade.
  Use this whenever the user asks how to install Umbraco, get started with Umbraco, create or spin
  up a new Umbraco site or project, set Umbraco up locally, pick which Umbraco version to start on,
  skip or automate the install wizard, install Umbraco in a pipeline or container, try a
  nightly or prerelease build, or why a fresh site is stuck on the installer, can't log in after an
  automated install, or upgrades the database by itself on boot. SKIP: production appsettings,
  secrets and load-balancing roles (umbraco-configuration), the maintenance page shown during an
  upgrade (umbraco-custom-maintenance-page), hosting in IIS or Docker, upgrading between major
  versions, Umbraco Cloud, non-Umbraco projects and Umbraco below 17.
---

# Umbraco installation

new-project.md and unattended.md cover parts of one job, not competing approaches: a scripted
setup usually needs both.

| Task | Reference |
|---|---|
| New project: requirements, installing the templates, which Umbraco version you get, `dotnet new umbraco` options, IDEs, macOS/Linux, adding a project to an existing solution, the install wizard | [new-project.md](references/new-project.md) |
| No wizard: unattended install for CI, tests, containers and every developer's fresh clone; unattended upgrades, including load-balanced sites | [unattended.md](references/unattended.md) |
| Nightly and prerelease builds | [nightly-builds.md](references/nightly-builds.md) |

**Open the reference for the task before giving any command or configuration.** The docs pages
the references link carry stale snippets for 17, and the references list the corrections and the
traps the docs leave out: which version the templates give you, floating LTS versions, and the
unattended password policy.

## Version compatibility

Targets **Umbraco 17+** on .NET 10. The references were checked by hand against Umbraco.Templates
17.8.2 (on SQLite) and 18.3.2, and the Umbraco 17.8.2 source; when you rely on that, say it comes
from this skill, not from a check you ran. Upgrade migrations run in the background from 17.3, and
load-balanced servers coordinate an unattended upgrade between themselves from 17.5.

## Best practices

- **Decide the version before the template, and pin it.** The default templates give the latest
  major, not 17, and `-r LTS` floats: see
  [new-project.md](references/new-project.md#which-umbraco-you-get).
- **Keep install credentials out of committed files.** The unattended admin password is plain text,
  and the template commits it in `appsettings.Development.json`: see
  [unattended.md](references/unattended.md#from-the-template).

## Validation

Objective assertions live in [`evals/evals.json`](evals/evals.json); run them with
`umbraco-skill-evaluator`, following [`evals/README.md`](evals/README.md). This skill ships no
`assets/`, so its coverage tier is **Documented**: an eval graded the guidance and no code ran in
the gate.
