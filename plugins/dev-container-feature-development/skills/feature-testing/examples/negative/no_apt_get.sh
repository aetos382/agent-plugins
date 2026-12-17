#!/usr/bin/env bash
# Negative test: a required tool is missing and apt-get is unavailable.
#
# install.sh exits with status 1, says that a Debian- or Ubuntu-based image is needed, and installs
# nothing. Covers the dependency handling in src/mytool/install.sh. debian:12 lacks curl, so
# install.sh needs apt-get to install it.
set -euo pipefail

fail() {
  echo "FAIL: $*" >&2
  exit 1
}

stderr_file="$(mktemp)"
container=''
trap 'rm -f "${stderr_file}"; [ -z "${container}" ] || docker rm -f "${container}" >/dev/null' EXIT
container="$(docker run -d --label dev-container-feature-development.negative-test=mytool/no_apt_get \
  -v "${PWD}/src/mytool:/mnt/f:ro" debian:12 sleep infinity)"

# The case needs an image without curl, so that install.sh has a package to install.
docker exec "${container}" sh -c '! command -v curl' >/dev/null ||
  fail 'the image already has curl, so install.sh would not need apt-get.'
docker exec "${container}" mv /usr/bin/apt-get /usr/bin/apt-get.disabled

status=0
docker exec -e VERSION=latest "${container}" sh /mnt/f/install.sh 2>"${stderr_file}" || status=$?
cat "${stderr_file}" >&2

[ "${status}" -eq 1 ] || fail "expected exit status 1, got ${status}."
grep -qF 'mytool: a dependency has to be installed, but apt-get is not available. Use a Debian- or Ubuntu-based image.' "${stderr_file}" ||
  fail 'the message about apt-get is missing.'
docker exec "${container}" test ! -e /usr/local/bin/mytool ||
  fail '/usr/local/bin/mytool exists.'
