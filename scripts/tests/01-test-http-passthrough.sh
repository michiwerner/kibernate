#!/usr/bin/env bash

set -eo pipefail

cd "$(dirname "$0")"/../../
source "$(dirname "$0")/lib.sh"

reset_kibernate

reset_kibernate

function finally() {
  set +eo pipefail
  uninstall_kibernate
  uninstall_kibernate
  kubectl delete deployment testtarget
  kubectl delete service testtarget
}
trap finally EXIT

kubectl create deployment testtarget --image=nginxinc/nginx-unprivileged:latest --replicas=1 --port=8080
kubectl expose deployment testtarget --port=8080 --target-port=8080
./scripts/install-helm-chart.sh -f ./configs/tests/helm/01-test-http-passthrough.yml
kubectl wait --for=condition=available --timeout=60s deployment/testtarget
wait_for_kibernate_ready

kubectl run -i --rm test --image=curlimages/curl:8.1.1 --restart=Never -- /bin/sh -c "set -eo pipefail; sleep 10; curl --connect-timeout 5 'http://kibernate:8080' | tee > /tmp/curl_out.txt; echo; cat /tmp/curl_out.txt | grep 'Thank you for using nginx.'"