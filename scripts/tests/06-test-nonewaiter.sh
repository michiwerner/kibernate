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

kubectl create deployment testtarget --image=nginxinc/nginx-unprivileged:latest --replicas=0 --port=8080
kubectl expose deployment testtarget --port=8080 --target-port=8080
./scripts/install-helm-chart.sh -f ./configs/tests/helm/06-test-nonewaiter.yml
kubectl wait --for=condition=available --timeout=60s deployment/kibernate

# while the target is scaled down, the noneWaiter middleware answers 503
kubectl run -i --rm test --image=curlimages/curl:8.1.1 --restart=Never -- /bin/sh -c "set -eo pipefail; sleep 10; code=\$(curl -s -o /tmp/body.txt -w '%{http_code}' 'http://kibernate:8080'); echo \"status=\$code\"; cat /tmp/body.txt; echo; [ \"\$code\" = '503' ] && grep -q 'Service Unavailable' /tmp/body.txt"

# the request above triggered activation; once ready, requests pass through to nginx
wait_for_scale_up testtarget
kubectl run -i --rm test --image=curlimages/curl:8.1.1 --restart=Never -- /bin/sh -c "set -eo pipefail; sleep 15; curl -s 'http://kibernate:8080' | grep 'Thank you for using nginx.'"
