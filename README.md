# kibernate

This project aims to provide a solution to the use case where you have HTTP-based services running in a Kubernetes cluster
which have low utilization and you want to save money by shutting them down when they are not in use.

**Please be advised that the current implementation is a proof of concept / MVP / Pre-Alpha that had to be cranked out in very short time
because it was needed for a project. It is not production ready and has not been tested in a real world scenario.**

Licensed under the Apache License, Version 2.0 (the "License");
you may not use this project except in compliance with the License.
You may obtain a copy of the License at

http://www.apache.org/licenses/LICENSE-2.0

**Unless required by applicable law or agreed to in writing, software
distributed under the License is distributed on an "AS IS" BASIS,
WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
See the License for the specific language governing permissions and
limitations under the License.**

## Project State (as of 2025-12-28)

- **Status:** Proof of concept / MVP / pre-alpha. Not production-ready, not tested in a real-world scenario.
- **Stack:** C# / .NET 7 (`net7.0`), YARP reverse proxy, KubernetesClient, Helm chart for deployment.
- **Version:** Helm chart `0.2.0`, app `0.1.0-alpha.2`.
- **Branch:** `main` (clean working tree, up to date with origin).
- **CI:** `.github/workflows/main.yml` runs `make test-all` (minikube integration tests) on push to `main`; publishes Docker images to `ghcr.io/michiwerner/kibernate` on `v*` tags. `.github/workflows/helm.yml` lints/publishes the Helm chart.
- **Components implemented:**
  - Link: `http` (YARP reverse proxy)
  - Controller: `deployment` (scales a K8s Deployment 0↔1), `none`
  - Middlewares: `activity`, `fixedresponse`, `connectwaiter`, `loadingwaiter`, `nonewaiter`, `uploadsavscanner`
  - Extensions: `readinesscheck`, `companiondeployment`, `scheduledalwayson`
- **Tests:** xUnit unit tests in `tests/Kibernate.Tests` (`make unit-test`) plus 10 shell-based integration tests (`scripts/tests/01..10`) run against a kind cluster via `make test-all`.
- **Build:** `dotnet build kibernate.csproj -c Release`; Docker multi-stage build in `package/docker/Dockerfile`; `make` targets for test/build/helm.
- **Config:** Runtime config at `/etc/kibernate/kibernate.yml` (YAML, underscored keys), rendered by the Helm chart ConfigMap from `deployments/helm/kibernate-chart/values.yaml`.
- **See `AGENTS.md`** for agent-oriented instructions (layout, conventions, component types).