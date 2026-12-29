#!/usr/bin/env bash

set -eo pipefail

cd "$(dirname "$0")"/../../
source "$(dirname "$0")/lib.sh"

uninstall_kibernate

function finally() {
  set +eo pipefail
  uninstall_kibernate
  kubectl delete deployment testtarget
  kubectl delete service testtarget
}
trap finally EXIT

kubectl create deployment testtarget --image=nginxinc/nginx-unprivileged:latest --replicas=1 --port=8080
kubectl expose deployment testtarget --port=8080 --target-port=8080
./scripts/install-helm-chart.sh -f ./configs/tests/helm/04-test-http-deactivation.yml
kubectl wait --for=condition=available --timeout=60s deployment/kibernate
wait_for_scale_down testtarget
