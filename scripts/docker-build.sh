#!/usr/bin/env bash

set -eo pipefail

cd "$(dirname "$0")"/..

docker build -f package/docker/Dockerfile -t kibernate:latest .

if [[ -n "$(command -v kind)" ]] && kind get clusters 2>/dev/null | grep -q '^kibernate-test$'; then
  echo "kind cluster kibernate-test exists - loading image into kind"
  kind load docker-image kibernate:latest --name kibernate-test
fi

