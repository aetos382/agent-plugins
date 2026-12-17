#!/usr/bin/env bash
# Negative test: an unsupported architecture.
#
# install.sh exits with status 1 and names the architecture, before any package is installed or
# anything is downloaded. Covers the architecture check in src/mytool/install.sh.
#
# `linux32` (from util-linux) makes `uname -m` report `i686` on an x86_64 host, which exercises the
# check without emulating another CPU. Only an x86_64 host can report `i686` this way, so the test
# does not apply elsewhere.
set -euo pipefail

fail() {
  echo "FAIL: $*" >&2
  exit 1
}

# Assigned first, so that `set -e` stops the test when `docker info` fails. Inside `[`, the failure
# would go unnoticed, and the empty value would read as another architecture.
host_arch="$(docker info --format '{{.Architecture}}')"
[ -n "${host_arch}" ] || fail 'docker info reported no architecture.'
if [ "${host_arch}" != x86_64 ]; then
  echo "Not run: linux32 reports i686 only on an x86_64 host, not ${host_arch}." >&2
  exit 77
fi

stderr_file="$(mktemp)"
container=''
trap 'rm -f "${stderr_file}"; [ -z "${container}" ] || docker rm -f "${container}" >/dev/null' EXIT
container="$(docker run -d --label dev-container-feature-development.negative-test=mytool/unsupported_architecture \
  -v "${PWD}/src/mytool:/mnt/f:ro" debian:12 sleep infinity)"
# The check of curl at the end needs an image without curl.
docker exec "${container}" sh -c '! command -v curl' >/dev/null ||
  fail 'the image already has curl, so the check of curl at the end would fail whatever install.sh does.'

status=0
docker exec "${container}" linux32 sh /mnt/f/install.sh 2>"${stderr_file}" || status=$?
cat "${stderr_file}" >&2

[ "${status}" -eq 1 ] || fail "expected exit status 1, got ${status}."
grep -qF "mytool: unsupported architecture 'i686'." "${stderr_file}" ||
  fail 'the message about the architecture is missing.'
# curl would be there if install.sh had installed the dependencies before the architecture check.
docker exec "${container}" sh -c '! command -v curl' >/dev/null ||
  fail 'curl was installed before the architecture check.'
