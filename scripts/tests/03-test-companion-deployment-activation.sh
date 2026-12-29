#!/usr/bin/env bash

set -eo pipefail

cd "$(dirname "$0")"/../../
source "$(dirname "$0")/lib.sh"

uninstall_kibernate

function finally() {
  set +eo pipefail
  uninstall_kibernate
  kubectl delete pod test > /dev/null 2>&1 # this will fail under normal circumstances, thus all outputs are hidden
  kubectl delete deployment testtarget
  kubectl delete deployment testtarget-companion1
  kubectl delete deployment testtarget-companion2
  kubectl delete service testtarget
  kubectl delete service testtarget-companion1
  kubectl delete service testtarget-companion2
}
trap finally EXIT

kubectl create deployment testtarget --image=nginxinc/nginx-unprivileged:latest --replicas=0 --port=8080
kubectl create deployment testtarget-companion1 --image=nginxinc/nginx-unprivileged:latest --replicas=0 --port=8080
kubectl create deployment testtarget-companion2 --image=nginxinc/nginx-unprivileged:latest --replicas=0 --port=8080
kubectl expose deployment testtarget --port=8080 --target-port=8080
kubectl expose deployment testtarget-companion1 --port=8080 --target-port=8080
kubectl expose deployment testtarget-companion2 --port=8080 --target-port=8080
./scripts/install-helm-chart.sh -f ./configs/tests/helm/03-test-companion-deployment-activation.yml
kubectl wait --for=condition=available --timeout=60s deployment/kibernate
kubectl run -i --rm test --image=curlimages/curl:8.1.1 --restart=Never -- /bin/sh -c "sleep 10; curl 'http://kibernate:8080'; exit 0"
wait_for_scale_up testtarget
wait_for_scale_up testtarget-companion1
wait_for_scale_up testtarget-companion2
