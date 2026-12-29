#!/usr/bin/env bash

set -eo pipefail

kind create cluster --name kibernate-test --image kindest/node:v1.30.0
