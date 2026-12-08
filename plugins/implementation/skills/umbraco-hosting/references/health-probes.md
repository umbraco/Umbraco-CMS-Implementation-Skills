# Health probes

Point a load balancer, Docker, Kubernetes or App Service at Umbraco's liveness and readiness
endpoints. These are infrastructure probes, not the backoffice Health Check dashboard (custom
checks there are the `umbraco-health-check` skill). Hosting itself is [iis.md](iis.md) and
[docker.md](docker.md), which also covers pods that rebuild their indexes on every restart.

## Building blocks (fetch the docs before implementing)

- **The endpoints and platform examples**: [Health probes](https://docs.umbraco.com/umbraco-cms/17.latest/run-in-production/infrastructure-and-ops/server-setup/health-probes.md)

## The endpoints

From Umbraco **17.3**, `app.UseUmbraco()` maps both; there is no code or setting to add. Both are
anonymous and answer during the upgrade maintenance page.

| Endpoint | Returns | Use it for |
|---|---|---|
| `GET /umbraco/api/health/live` | 200 whenever the process responds | Liveness: should the orchestrator restart this instance? |
| `GET /umbraco/api/health/ready` | 200 only when Umbraco is running; 503 while it boots, installs or upgrades | Readiness: should this instance get traffic? Load balancers, App Service Health check, Kubernetes readiness |

**Never use `/ready` as a liveness probe.** An unattended upgrade returns 503 for as long as its
migrations run, and a liveness probe that fails restarts the instance in the middle of them. On a
slow first boot, give liveness a `startupProbe` or a long `initialDelaySeconds` rather than
pointing it at `/ready`.

Below 17.3 neither endpoint exists: upgrade, or map ASP.NET Core
[health checks](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks) yourself.

## Docker

The `mcr.microsoft.com/dotnet/aspnet:10.0` image has neither `curl` nor `wget`, so the docs'
Compose `healthcheck` (`curl -f .../ready`) fails every time and the container never becomes
healthy. Install `curl` in the final stage as root (after `USER root`; the template's `base` stage has
already switched to `$APP_UID`), then switch back with `USER $APP_UID`:

```dockerfile
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
HEALTHCHECK --interval=10s --timeout=5s --start-period=60s --retries=3 \
  CMD curl -fsS http://localhost:8080/umbraco/api/health/ready || exit 1
```

Kubernetes `httpGet` probes need no tool in the image: use them instead where the orchestrator
probes over HTTP.

## Load balancers

Set the balancer's health check path to `/umbraco/api/health/ready`, so an instance leaves the
pool while it boots or upgrades. If `/umbraco` is restricted by IP (`umbraco-security` →
`references/hardening.md`), the balancer's probe
addresses must still reach `/umbraco/api/health/*`. The docs' IIS rule already exempts
`umbraco/api`; an nginx or WAF rule needs the exemption added.

## Docs corrections (Umbraco 17)

| Docs say | Problem | Do instead |
|---|---|---|
| Docker Compose tab: `test: ["CMD", "curl", "-f", "http://localhost:8080/umbraco/api/health/ready"]` | `curl` isn't in the .NET 10 ASP.NET image | Install `curl` in the image, as above |

## Done

Tell the user which endpoint each probe uses and why liveness isn't `/ready`, and that the probes
were not run unless you ran them.
