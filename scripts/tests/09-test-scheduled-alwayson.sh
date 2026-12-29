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

kubectl create deployment testtarget --image=nginxinc/nginx-unprivileged:latest --replicas=0 --port=8080
kubectl expose deployment testtarget --port=8080 --target-port=8080
./scripts/install-helm-chart.sh -f ./configs/tests/helm/09-test-scheduled-alwayson.yml
kubectl wait --for=condition=available --timeout=60s deployment/kibernate

# no HTTP request is made: the scheduledAlwaysOn extension (autostart, window covers
# the whole day) scales the target up on its own
wait_for_scale_up testtarget 120

# deactivation is blocked while inside the always-on window, even past the idle timeout
sleep 30
current=$(kubectl get deployments.apps testtarget -o=jsonpath='{.status.availableReplicas}')
if [ "$current" != "1" ]; then
  echo "Expected testtarget to stay scaled up inside the always-on window, got '${current:-<empty>}'"
  dump_kibernate_logs
  exit 1
fi
