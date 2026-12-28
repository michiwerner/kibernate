#!/usr/bin/env bash

set -eo pipefail

minikube start --driver=docker -p kibernate-test
minikube profile kibernate-test
