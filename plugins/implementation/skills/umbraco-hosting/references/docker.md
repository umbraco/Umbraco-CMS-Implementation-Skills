# Docker

Run Umbraco 17+ in containers: Docker Compose on a developer machine, and a production image
behind a TLS-terminating proxy or orchestrator. Probes are in [health-probes.md](health-probes.md);
Windows hosting without containers is [iis.md](iis.md).

## Contents

- [Building blocks](#building-blocks-fetch-the-docs-before-implementing): the docs pages to fetch first
- [Local development with Docker Compose](#local-development-with-docker-compose): read when setting up a local container environment
- [A production image](#a-production-image): read when writing or reviewing a Dockerfile for any shared environment
- [HTTPS behind the proxy](#https-behind-the-proxy): read when the backoffice login fails with ID2083, or before going live
- [What must outlive the container](#what-must-outlive-the-container): read when media, the database, logs or sign-ins disappear after a redeploy
- [Restarts and memory](#restarts-and-memory): read when every restart rebuilds the indexes, or the container is killed under load
- [Docs corrections](#docs-corrections-umbraco-17): read before following a linked docs page
- [Done](#done): what to tell the user

## Building blocks (fetch the docs before implementing)

- **Local Docker Compose**: [Running Umbraco in Docker using Docker Compose](https://docs.umbraco.com/umbraco-cms/17.latest/get-started/installation/running-umbraco-on-docker-locally.md)
- **Production considerations**: [Running Umbraco in Docker](https://docs.umbraco.com/umbraco-cms/17.latest/run-in-production/infrastructure-and-ops/server-setup/running-umbraco-in-docker.md)
- **Machine identifier**: [Hosting settings](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/configuration/hostingsettings.md)
- **Imaging memory limits**: [Imaging settings](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/configuration/imagingsettings.md)
- **Data Protection in containers** (Microsoft): [key storage](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/default-settings)

The `Umbraco.Templates` package generates the Docker files: `dotnet new umbraco --add-docker`
adds `Dockerfile`, `.dockerignore` and `entrypoint.sh` to the project, and
`dotnet new umbraco-compose` adds the Compose setup. Start from those rather than writing a
Dockerfile from memory.

## Local development with Docker Compose

1. In an empty solution folder: `dotnet new umbraco -n <Project> --add-docker`, then, in the same
   folder (the one *containing* the project folder), `dotnet new umbraco-compose -P "<Project>"`.
   `-P` must match the project name exactly; `--Port` (default `44372`) and `--DatabasePassword`
   are optional.
2. `docker compose up` builds the site (Debug, `ASPNETCORE_ENVIRONMENT=Development`) and a SQL
   Server container, which creates `umbracoDb` on first run.
3. Browse to **`https://localhost:<Port>`**. The container serves HTTPS with a self-signed
   certificate generated into `./certs` on first start; run `trust-cert.sh` (macOS, Linux) or
   `trust-cert.ps1` (Windows) once to stop browser warnings. There is no unattended install, so
   the first visit runs the install wizard; the umbraco-installation skill automates it.
4. **`.env` holds the secrets**: the certificate password and the imaging `HMACSecretKey`, both
   generated, and the database password, which is `Password1234` unless you pass
   `--DatabasePassword`. `.dockerignore` keeps it out of the image but nothing keeps it out of
   git: add it to `.gitignore`.
5. Media, `Views`, `wwwroot/css`, `wwwroot/scripts` and `umbraco/models` are bind-mounted from the
   project, so they are editable in the IDE. Razor file watching doesn't work through the mount:
   restart the container to see view changes. `docker compose watch` rebuilds when the source-code
   models change. `docker compose down --volumes` deletes the database.

The docs' second option, a plain `docker run` of a SQLite image, needs two changes: see its row in
[Docs corrections](#docs-corrections-umbraco-17).

## A production image

The `--add-docker` Dockerfile is built for local development: its `entrypoint.sh` generates a
self-signed certificate and starts as root to `chown` bind mounts before dropping to the app user.
For a shared environment keep its build stages and change the final stage:

- **Build Release** (the Dockerfile's default; Compose overrides it to Debug).
- **Drop the dev entrypoint**: no `gosu`, no `openssl`, no certificate. Run
  `ENTRYPOINT ["dotnet", "<Project>.dll"]`. TLS terminates at the proxy or ingress; the container
  serves HTTP on 8080 (`ASPNETCORE_HTTP_PORTS`, set by the base image).
- **Run as the non-root app user, and give it the folders it writes.** `/app` belongs to root, so
  create and `chown` them as root (the template's `base` stage has already switched to
  `$APP_UID`) before switching back:
  ```dockerfile
  USER root
  RUN mkdir -p umbraco/Data umbraco/Logs wwwroot/media && chown -R $APP_UID:$APP_UID umbraco wwwroot/media
  USER $APP_UID
  ```
  Without it Umbraco can't create `umbraco/` and never starts serving (it logs
  `System.TimeoutException: Cannot acquire MainDom`). A bind-mounted host folder must be writable
  by UID 1654 as well.
- **Configuration and secrets from the environment** (`ConnectionStrings__umbracoDbDSN` and
  `ConnectionStrings__umbracoDbDSN_ProviderName`, `ASPNETCORE_ENVIRONMENT`, `Umbraco__CMS__...`), set by the orchestrator or its secret store,
  never baked into the image. Which settings is `umbraco-configuration`'s job.
- **No file editing in the running container.** Ship templates, CSS and scripts in the image, and
  use ModelsBuilder `SourceCode*` in development and `Nothing` in production, as the production
  docs page says.
- **Health check**: the base image has no `curl` or `wget`; see
  [health-probes.md](health-probes.md#docker).
- **More than one replica is load balancing**: roles, a shared media store, a shared key ring and
  Examine settings are in `umbraco-configuration` → `references/load-balanced.md`. SQLite is
  for a single container only.

## HTTPS behind the proxy

`Umbraco:CMS:Global:UseHttps` defaults to `true`, and with it the backoffice's OpenID Connect
endpoints refuse any request the app sees as HTTP. Behind a TLS-terminating proxy, ingress or
load balancer, every request arrives as HTTP, so the login fails with `error:invalid_request ...
This server only accepts HTTPS requests` (`ID2083`). Fix it by making the app see the original
scheme: forwarded headers, trusting only the real proxy, as in
`umbraco-security` → `references/https.md`. Keep `UseHttps`
`true` in production.

## What must outlive the container

Anything written inside the container is lost when it is replaced, which is every deployment.

| Path in the container | Holds | Put it on |
|---|---|---|
| `/app/umbraco/Data` | SQLite database (if used), temp files, Examine indexes | A volume |
| `/app/umbraco/Logs` | Log files | A volume, or a Serilog sink to central logging instead |
| `/app/wwwroot/media` | Uploaded media | Blob storage (`umbraco-configuration` → `references/azure-app-service.md`) or a volume |
| `/home/app/.aspnet/DataProtection-Keys` | Data Protection key ring (backoffice sign-in, antiforgery) | A volume or an external key store; otherwise every redeploy signs editors out |

## Restarts and memory

- **Every restart rebuilds the indexes and cache.** Umbraco derives the machine identifier from
  the host name, which changes with each container. From 17.6 set
  `Umbraco__CMS__Hosting__MachineIdentifier` to a value that is stable per instance (a StatefulSet
  ordinal, for example). App Service needs nothing: it uses `WEBSITE_INSTANCE_ID`.
- **Killed under load.** Image processing decodes full-size originals. From 17.8,
  `Umbraco__CMS__Imaging__Memory__Enabled=true` bounds it from the container's memory limit.

## Docs corrections (Umbraco 17)

| Docs say | Problem | Do instead |
|---|---|---|
| Docker Compose: access the site at `http://localhost:44372` | The Compose file maps that port to the container's HTTPS port (8081) | `https://localhost:44372`, after trusting `./certs/aspnetcore.crt` with the `trust-cert` script |
| Docker Compose: the generated folder structure | Leaves out `entrypoint.sh`, `trust-cert.sh`, `trust-cert.ps1` and `certs/`, and doesn't say `.env` holds the secrets (two generated, and a `Password1234` database password by default) | Expect them; pass `--DatabasePassword`, and keep `.env` out of git |
| Docker Compose, SQLite option: `docker run -p 8080:8080`, then use the site | Plain HTTP, so the backoffice login fails with ID2083; the database lives in the container | Local only: set `Umbraco__CMS__Global__UseHttps=false` and mount `/app/umbraco/Data` |
| Running Umbraco in Docker: remove `UseHttpsValidator` and the HSTS health check when TLS terminates at a proxy | Only lets `UseHttps=false` boot in Production mode: backoffice cookies are then no longer secure-only, and with `UseHttps` left `true` the login still fails | Configure forwarded headers and keep `UseHttps` `true` |

## Done

Tell the user how the image is built and run, which paths are on volumes or external stores and
which are still inside the container, how HTTPS reaches the app, and what is left to them
(registry, orchestrator, secrets, load balancing). Don't say an image was built or a container
booted unless you did it.
