#!/usr/bin/env bash

set -eo pipefail

cd "$(dirname "$0")"/../../

function finally() {
  set +eo pipefail
  kubectl delete deployment testtarget
  kubectl delete deployment testtarget-companion1
  kubectl delete deployment testtarget-companion2
  kubectl delete service testtarget
  kubectl delete service testtarget-companion1
  kubectl delete service testtarget-companion2
}
trap finally EXIT

kubectl create deployment testtarget --image=nginxinc/nginx-unprivileged:latest --replicas=1 --port=8080
kubectl create deployment testtarget-companion1 --image=nginxinc/nginx-unprivileged:latest --replicas=1 --port=8080
kubectl create deployment testtarget-companion2 --image=nginxinc/nginx-unprivileged:latest --replicas=1 --port=8080
kubectl expose deployment testtarget --port=8080 --target-port=8080
kubectl expose deployment testtarget-companion1 --port=8080 --target-port=8080
kubectl expose deployment testtarget-companion2 --port=8080 --target-port=8080
./scripts/install-helm-chart.sh -f ./configs/tests/helm/05-test-companion-deployment-deactivation.yml
kubectl wait --for=condition=available --timeout=60s deployment/kibernate
wait_for_scale_down() {
  local deployment=$1
  local start
  start=$(date +%s)
  while true; do
    local currentReplicas
    currentReplicas=$(kubectl get deployments.apps "$deployment" -o=jsonpath='{.status.availableReplicas}')
    if [ "$currentReplicas" != "1" ]; then
      break
    fi
    if [ $(($(date +%s) - start)) -gt 60 ]; then
      echo "Timeout waiting for $deployment to scale down"
      exit 1
    fi
    sleep 1
  done
}
wait_for_scale_down testtarget
wait_for_scale_down testtarget-companion1
wait_for_scale_down testtarget-companion2
