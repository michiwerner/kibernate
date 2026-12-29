#!/usr/bin/env bash

set -eo pipefail

if kind get clusters 2>/dev/null | grep -q '^kibernate-test$'; then
  echo "kind cluster kibernate-test already exists - reusing it"
else
  kind create cluster --name kibernate-test --image kindest/node:v1.30.0
fi
