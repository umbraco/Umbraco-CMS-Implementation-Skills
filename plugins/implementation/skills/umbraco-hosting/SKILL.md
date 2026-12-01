---
name: umbraco-hosting
description: >
  Host Umbraco 17+ on IIS or in Docker and point load balancers and orchestrators at its health
  probes. Use this whenever the user asks to deploy Umbraco to IIS or Windows Server, set up the app
  pool, Hosting Bundle or folder permissions, run Umbraco in Docker, Docker Compose, a container or
  Kubernetes, write a production Dockerfile, keep media and logins across redeploys, or add a
  liveness or readiness probe. Also use it for HTTP Error 500.19 or 500.30, a 405 when saving,
  editors logged out after a recycle or redeploy, a container that won't start or stays unhealthy,
  indexes rebuilt on every restart, or ID2083 "This server only accepts HTTPS requests" at the
  backoffice login. SKIP: appsettings, load-balancing roles and Azure App Service
  (umbraco-configuration); HTTPS redirection, forwarded headers and locking down /umbraco
  (umbraco-security); new projects and unattended install (umbraco-installation); backoffice Health
  Checks (umbraco-health-check); Umbraco Cloud; non-Umbraco projects; Umbraco < 17.
---

# Umbraco hosting

Where the site runs, not how it is configured. The references are parts of one job, not
competing approaches: a containerised site behind a load balancer needs docker.md and
health-probes.md together.

| Task | Reference |
|---|---|
| IIS on Windows Server or a developer machine: Hosting Bundle, app pool, publishing, folder permissions, `web.config`, environment variables, IIS error codes | [iis.md](references/iis.md) |
| Docker and Kubernetes: Docker Compose for local development, a production image, what to put on volumes, HTTPS behind the proxy or ingress, restarts that rebuild the indexes | [docker.md](references/docker.md) |
| Liveness and readiness endpoints for a load balancer, Docker, Kubernetes or App Service | [health-probes.md](references/health-probes.md) |

**Open the reference for the task before giving any command, configuration or Dockerfile.** The
Umbraco docs pages they link are behind Umbraco 17 in places, and the references list the
corrections: the docs' Docker health check calls `curl`, which the .NET 10 image doesn't have, and
their SQLite container serves plain HTTP, which the backoffice login refuses by default. When you
pass a correction on, say it comes from this skill, not from a docs page you checked.

## Version compatibility

Targets **Umbraco 17+** on .NET 10 (`net10.0`, the `mcr.microsoft.com/dotnet/aspnet:10.0` image,
the .NET 10 Hosting Bundle). The health probe endpoints exist from 17.3,
`Hosting:MachineIdentifier` from 17.6, and the imaging memory limits from 17.8: check the
site's installed `Umbraco.Cms` version before relying on them.

## Best practices

- **The host owns HTTPS; Umbraco must still see it.** Bind HTTPS in IIS; behind a TLS-terminating
  proxy or ingress, make the app see the original scheme rather than turning `UseHttps` off. Why,
  and the fix: [docker.md](references/docker.md#https-behind-the-proxy).
- **Keep the state off the box you replace.** Media, `umbraco/Data`, `umbraco/Logs` and the Data
  Protection key ring outlive a container or a redeploy only when they live on a volume, shared
  storage or an external store.
- **Grant write access to the folders Umbraco writes, and nothing else.** The app pool identity or
  the container user needs Modify on a short list of folders, not on the whole site.
- **One build, configured per environment.** Secrets and per-server values go in environment
  variables set by the host or pipeline, never in a deployed `web.config` or a committed file:
  which settings is [`umbraco-configuration`](../umbraco-configuration/SKILL.md)'s job.

## Validation

Objective assertions live in [`evals/evals.json`](evals/evals.json); run them with
`umbraco-skill-evaluator`, following [`evals/README.md`](evals/README.md). This skill ships no
`assets/`, so its coverage tier is **Documented**: an eval graded the guidance and nothing ran in
the gate. The `web.config` and Dockerfile lines in the references are uncompiled excerpts; the
Umbraco docs pages they link and the `Umbraco.Templates` Docker files are the source to start from.
