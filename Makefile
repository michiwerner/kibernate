unit-test:
	dotnet test tests/Kibernate.Tests/Kibernate.Tests.csproj -c Release

deploy-testtarget:
	./scripts/deploy-testtarget.sh

install-helm-chart:
	./scripts/install-helm-chart.sh

prepare-testing-env:
	./scripts/prepare-testing-env.sh

tear-down-testing-env:
	./scripts/tear-down-testing-env.sh

test-all: prepare-testing-env docker-build \
	01-test-http-passthrough \
	02-test-http-activation \
	03-test-companion-deployment-activation \
	04-test-http-deactivation \
	05-test-companion-deployment-deactivation \
	06-test-nonewaiter \
	07-test-fixedresponse \
	08-test-loadingwaiter \
	09-test-scheduled-alwayson \
	10-test-none-controller \
	tear-down-testing-env

docker-build:
	./scripts/docker-build.sh

helm-lint:
	helm lint --strict ./deployments/helm/kibernate-chart

helm-package:
	helm package -d ./deployments/helm ./deployments/helm/kibernate-chart

helm-publish:
	helm push ./deployments/helm/kibernate-chart-*.tgz oci://ghcr.io/michiwerner

docker-buildx-push-ghcr:
ifndef IMAGE_TAGS
	$(error IMAGE_TAGS is undefined)
endif
	./scripts/docker-buildx-push-ghcr.sh $(IMAGE_TAGS)

01-test-http-passthrough:
	./scripts/tests/01-test-http-passthrough.sh

02-test-http-activation:
	./scripts/tests/02-test-http-activation.sh

03-test-companion-deployment-activation:
	./scripts/tests/03-test-companion-deployment-activation.sh

04-test-http-deactivation:
	./scripts/tests/04-test-http-deactivation.sh

05-test-companion-deployment-deactivation:
	./scripts/tests/05-test-companion-deployment-deactivation.sh

06-test-nonewaiter:
	./scripts/tests/06-test-nonewaiter.sh

07-test-fixedresponse:
	./scripts/tests/07-test-fixedresponse.sh

08-test-loadingwaiter:
	./scripts/tests/08-test-loadingwaiter.sh

09-test-scheduled-alwayson:
	./scripts/tests/09-test-scheduled-alwayson.sh

10-test-none-controller:
	./scripts/tests/10-test-none-controller.sh
