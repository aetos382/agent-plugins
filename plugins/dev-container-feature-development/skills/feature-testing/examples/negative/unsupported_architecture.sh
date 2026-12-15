#!/usr/bin/env bash
# Negative test: an unsupported architecture.
#
# install.sh exits with status 1 and names the architecture, before any package is installed or
# anything is downloaded. Covers the architecture check in src/mytool/install.sh.
#
# `linux32` (from util-linux) makes `uname -m` report `i686` on an x86_64 host, which exercises the
# check without emulating another CPU. Other hosts have no such switch, so the test does not apply
# there.
set -euo pipefail

fail() {
  echo "FAIL: $*" >&2
  exit 1
}

if [ "$(docker info --format '{{.Architecture}}')" != x86_64 ]; then
  echo 'Not run: linux32 reports i686 only on an x86_64 host.' >&2
  exit 77
fi

container="$(docker run -d -v "${PWD}/src/mytool:/mnt/f:ro" debian:12 sleep infinity)"
stderr_file="$(mktemp)"
trap 'docker rm -f "${container}" >/dev/null; rm -f "${stderr_file}"' EXIT

status=0
docker exec "${container}" linux32 sh /mnt/f/install.sh 2>"${stderr_file}" || status=$?
cat "${stderr_file}" >&2

[ "${status}" -eq 1 ] || fail "expected exit status 1, got ${status}."
grep -qF "mytool: unsupported architecture 'i686'." "${stderr_file}" ||
  fail 'the message about the architecture is missing.'
# debian:12 has no curl; it would be there if install.sh had installed the dependencies first.
docker exec "${container}" sh -c '! command -v curl' >/dev/null ||
  fail 'curl was installed before the architecture check.'
