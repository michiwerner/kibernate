#!/usr/bin/env bash
# Shared helpers for the e2e test scripts in this directory. Source this file:
#   source "$(dirname "$0")/lib.sh"

KIBERNATE_DEPLOYMENT="${KIBERNATE_DEPLOYMENT:-kibernate}"

dump_kibernate_logs() {
  kubectl logs "deployment/$KIBERNATE_DEPLOYMENT" --tail=200 2>&1 || true
}

# Removes the kibernate release and waits until its pod is gone. Must run between
# tests: a leftover controller from a previous test (with its own short idleTimeout)
# would scale down the next test's freshly created target deployment, and without
# its companion extensions the companions would never scale down (issue #5).
uninstall_kibernate() {
  helm uninstall kibernate --wait 2>/dev/null || true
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

# Waits until the deployment has scaled back down from 1 available replica.
# First confirms the deployment actually reached 1 available replica: right after
# `kubectl create --replicas=1` the field is empty (or 0), and an empty value would
# make a bare `!= "1"` check pass instantly without verifying anything.
wait_for_scale_down() {
  local deployment=$1
  local timeout=${2:-120}
  wait_for_scale_up "$deployment" "$timeout" || return 1
  local start
  start=$(date +%s)
  while true; do
    local current
    current=$(kubectl get deployments.apps "$deployment" -o=jsonpath='{.status.availableReplicas}')
    if [ "$current" != "1" ]; then
      return 0
    fi
    if [ $(( $(date +%s) - start )) -gt "$timeout" ]; then
      echo "Timeout waiting for $deployment to scale down (last availableReplicas: '${current:-<empty>}')"
      dump_kibernate_logs
      return 1
    fi
    sleep 1
  done
}
