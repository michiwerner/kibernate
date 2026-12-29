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
  kubectl delete service testtarget
}
trap finally EXIT

kubectl create deployment testtarget --image=nginxinc/nginx-unprivileged:latest --replicas=1 --port=8080
kubectl expose deployment testtarget --port=8080 --target-port=8080
./scripts/install-helm-chart.sh -f ./configs/tests/helm/10-test-none-controller.yml
kubectl wait --for=condition=available --timeout=60s deployment/testtarget
kubectl wait --for=condition=available --timeout=60s deployment/kibernate

# requests pass through to nginx
kubectl run -i --rm test --image=curlimages/curl:8.1.1 --restart=Never -- /bin/sh -c "set -eo pipefail; sleep 10; curl -s 'http://kibernate:8080' | grep 'Thank you for using nginx.'"

# the none controller never scales down, even past the configured idle timeout
sleep 20
current=$(kubectl get deployments.apps testtarget -o=jsonpath='{.status.availableReplicas}')
if [ "$current" != "1" ]; then
  echo "Expected testtarget to stay at 1 replica with the none controller, got '${current:-<empty>}'"
  dump_kibernate_logs
  exit 1
fi
