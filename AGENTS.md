# AGENTS.md — Kibernate

## What this project is

Kibernate is a **proof-of-concept / pre-alpha** reverse proxy for Kubernetes that scales down
low-utilization HTTP services to zero replicas when idle, and scales them back up on incoming
requests. It is written in **C# / .NET 7** (`net7.0`) and deployed via a Helm chart.

> The README explicitly states it is **not production-ready** and has not been tested in a real
> environment. Preserve that caveat; do not remove or soften it.

## Repository layout

```
src/                     C# source — single project (kibernate.csproj / kibernate.sln)
  Program.cs             Entry point: loads config, builds KibernateEngine, runs it
  KibernateEngine.cs     Composition root: wires link + controller + middlewares + extensions
  Config.cs              YAML config model (deserialized from /etc/kibernate/kibernate.yml)
  Links/HttpLink.cs      YARP reverse proxy that forwards to the target service
  Controllers/           DeploymentController (scales K8s Deployment 0↔1), NoneController
  Middlewares/           Activity, FixedResponse, ConnectWaiter, LoadingWaiter,
                         NoneWaiter, UploadsAvScanner — applied before proxying
  Extensions/            ReadinessCheck, CompanionDeployment, ScheduledAlwaysOn
configs/                 testing.yml + per-test Helm value overrides
deployments/helm/        Helm chart (kibernate-chart)
package/docker/          Dockerfile (multi-stage, .NET 7)
scripts/                 Shell scripts for local testing (kind cluster), Docker, Helm
Makefile                 make targets: test-all, docker-build, helm-lint, helm-package, etc.
.github/workflows/       CI: unit tests + kind-based integration tests; GHCR publish on tags
```

## Architecture in one paragraph

`KibernateEngine` reads a YAML config (`/etc/kibernate/kibernate.yml`) that declares one **link**,
one **controller**, a list of **middlewares**, and a list of **extensions**. The `HttpLink` runs a
YARP reverse proxy. Incoming requests pass through the configured middleware chain (e.g.
`ActivityMiddleware` fires an event that tells the controller to activate the target). The
`DeploymentController` watches a Kubernetes Deployment's scale and flips it between 0 and 1
replica based on activity and an `idleTimeout`. Extensions can hook into status changes (e.g.
`ReadinessCheckExtension` blocks until the service reports ready).

## Build & test

```bash
dotnet build kibernate.csproj -c Release     # build
make test-all                                # full kind integration test suite (needs kind + helm + docker)
make helm-lint                               # helm lint --strict
make docker-build                            # local docker build
```

CI (`.github/workflows/main.yml`) runs `make unit-test` and `make test-all` on every push/PR using a kind cluster.
Docker images are published to `ghcr.io/michiwerner/kibernate` on `v*` tags.

## Conventions

- **Language:** C# targeting `net7.0`, `Nullable` enabled, `ImplicitUsings` disabled — add
  explicit `using` directives.
- **Config:** YAML with underscored naming convention; runtime config lives at
  `/etc/kibernate/kibernate.yml` (mounted by the Helm chart from a ConfigMap).
- **License header:** every `.cs` file starts with the Apache 2.0 copyright header
  (Copyright 2023 Michael Werner). Match it in new files.
- **No new dependencies** unless already present in `kibernate.csproj`
  (KubernetesClient, YamlDotNet, Yarp.ReverseProxy, nClam).
- **Tests:** unit tests live in `tests/Kibernate.Tests` (xUnit, run with `make unit-test` /
  `dotnet test`); end-to-end tests are shell scripts under `scripts/tests/` (`01`–`10`), driven
  by a kind cluster via `make test-all`. Shared e2e helpers (scale-up/scale-down waits) are in
  `scripts/tests/lib.sh`.
- **Branching:** work on `vibe/<slug>-<suffix>` branches; target PRs at `main`.

## Component types (for config-driven wiring)

| Kind        | Supported types                                                                 |
|-------------|---------------------------------------------------------------------------------|
| link        | `http`                                                                          |
| controller  | `deployment`, `none`                                                            |
| middleware  | `activity`, `fixedresponse`, `connectwaiter`, `loadingwaiter`, `nonewaiter`, `uploadsavscanner` |
| extension   | `readinesscheck`, `companiondeployment`, `scheduledalwayson`                  |
