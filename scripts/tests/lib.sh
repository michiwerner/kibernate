#!/usr/bin/env bash
# Shared helpers for the e2e test scripts in this directory. Source this file:
#   source "$(dirname "$0")/lib.sh"

KIBERNATE_DEPLOYMENT="${KIBERNATE_DEPLOYMENT:-kibernate}"

dump_kibernate_logs() {
  kubectl logs "deployment/$KIBERNATE_DEPLOYMENT" --tail=200 2>&1 || true
}

# Stops any kibernate controller pod left over from a previous test and waits until
# it is gone. Must run before a test creates its target deployments: a leftover
# controller from a previous test (with its own short idleTimeout) would scale
# down the next test's freshly created target deployment itself, and without its
# companion extensions the companions would never scale down (issue #5).
# Only the deployment/pod is deleted — the helm release and service stay, so the
# service ClusterIP and DNS entry remain stable across tests.
reset_kibernate() {
  kubectl delete deployment kibernate --ignore-not-found 2>/dev/null || true
  local start
  start=$(date +%s)
  while kubectl get pods -l app.kubernetes.io/name=kibernate --no-headers 2>/dev/null | grep -q .; do
    if [ $(( $(date +%s) - start )) -gt 60 ]; then
      echo "Timeout waiting for leftover kibernate pods to terminate"
      return 1
    fi
    sleep 1
  done
}

# Waits until the kibernate pod is ready AND the kibernate service has endpoints,
# so HTTP requests to http://kibernate:8080 are actually routable. Waiting only for
# the deployment's available condition is not enough: right after a (re)install
# the service can still have no endpoints, making connections time out.
wait_for_kibernate_ready() {
  local timeout=${1:-120}
  local start
  start=$(date +%s)
  while true; do
    local ready ips
    ready=$(kubectl get pods -l app.kubernetes.io/name=kibernate -o=jsonpath='{.items[*].status.conditions[?(@.type=="Ready")].status}' 2>/dev/null)
    ips=$(kubectl get endpoints kibernate -o=jsonpath='{.subsets[*].addresses[*].ip}' 2>/dev/null)
    if [ "$ready" = "True" ] && [ -n "$ips" ]; then
      return 0
    fi
    if [ $(( $(date +%s) - start )) -gt "$timeout" ]; then
      echo "Timeout waiting for kibernate to be ready (pod Ready: '${ready:-<none>}', endpoints: '${ips:-<none>}')"
      dump_kibernate_logs
      return 1
    fi
    sleep 1
  done
}

# Waits until the deployment reports exactly 1 available replica.
wait_for_scale_up() {
  local deployment=$1
  local timeout=${2:-90}
  local start
  start=$(date +%s)
  while true; do
    local current
    current=$(kubectl get deployments.apps "$deployment" -o=jsonpath='{.status.availableReplicas}')
    if [ "$current" = "1" ]; then
      return 0
    fi
    if [ $(( $(date +%s) - start )) -gt "$timeout" ]; then
      echo "Timeout waiting for $deployment to scale up to 1 available replica (last: '${current:-<empty>}')"
      dump_kibernate_logs
      return 1
    fi
    sleep 1
  done
}

# Waits until kibernate has scaled the deployment down to 0 replicas. Uses
# spec.replicas (not status.availableReplicas) as the condition: the deployment is
# created with --replicas=1, so spec.replicas starts at 1 and only kibernate's
# patch moves it to 0 — an empty/0 availableReplicas at creation can never satisfy
# this, so the check cannot false-pass. Also waits until no replica is available
# anymore, so the test verifies the pods are actually gone.
wait_for_scale_down() {
  local deployment=$1
  local timeout=${2:-120}
  local start
  start=$(date +%s)
  while true; do
    local spec current
    spec=$(kubectl get deployments.apps "$deployment" -o=jsonpath='{.spec.replicas}')
    current=$(kubectl get deployments.apps "$deployment" -o=jsonpath='{.status.availableReplicas}')
    if [ "$spec" = "0" ] && [ "$current" != "1" ]; then
      return 0
    fi
    if [ $(( $(date +%s) - start )) -gt "$timeout" ]; then
      echo "Timeout waiting for $deployment to scale down (spec.replicas: '${spec:-<empty>}', availableReplicas: '${current:-<empty>}')"
      dump_kibernate_logs
      return 1
    fi
    sleep 1
  done
}
