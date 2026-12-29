#!/usr/bin/env bash

set -eo pipefail

cd "$(dirname "$0")"/..

./scripts/prepare-testing-env.sh
trap './scripts/tear-down-testing-env.sh' EXIT

./scripts/docker-build.sh

for test_script in ./scripts/tests/[0-9]*.sh; do
  echo "=== running $test_script ==="
  "$test_script"
done
