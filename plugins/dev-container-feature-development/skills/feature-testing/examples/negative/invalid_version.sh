#!/usr/bin/env bash
# Negative test: a version with characters that could escape the download path.
#
# install.sh rejects '../1.2.3' with exit status 1 and does not install mytool. Covers the version
# check in src/mytool/install.sh.
set -euo pipefail

fail() {
  echo "FAIL: $*" >&2
  exit 1
}

# The test runs from the repository root. Each case starts its own container, so that what one case
# changes in it never affects another. The label tells the container apart from others on the same
# host, should the test be killed before its trap removes it.
# The trap is set before the container is started, so that nothing is left behind whichever step
# fails; it skips the container when `docker run` did not start one.
stderr_file="$(mktemp)"
container=''
trap 'rm -f "${stderr_file}"; [ -z "${container}" ] || docker rm -f "${container}" >/dev/null' EXIT
container="$(docker run -d --label dev-container-feature-development.negative-test=mytool/invalid_version \
  -v "${PWD}/src/mytool:/mnt/f:ro" debian:12 sleep infinity)"

status=0
docker exec -e VERSION='../1.2.3' "${container}" sh /mnt/f/install.sh 2>"${stderr_file}" || status=$?
# Shown in the log, so that a failure can be read from it.
cat "${stderr_file}" >&2

[ "${status}" -eq 1 ] || fail "expected exit status 1, got ${status}."
grep -qF "mytool: invalid version '../1.2.3'; expected something like 1.2.3." "${stderr_file}" ||
  fail 'the message about the invalid version is missing.'
docker exec "${container}" test ! -e /usr/local/bin/mytool ||
  fail '/usr/local/bin/mytool exists.'
