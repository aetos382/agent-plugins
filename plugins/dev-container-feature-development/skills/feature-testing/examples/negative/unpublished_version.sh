#!/usr/bin/env bash
# Negative test: a version that was never released.
#
# The download fails, and install.sh exits with status 1, names the archive it tried and the
# architecture, and does not install mytool. Covers the download failure in src/mytool/install.sh.
#
# The expected message names the architecture, so the test works it out from the Docker host and
# runs on every architecture the Feature is tested on.
set -euo pipefail

fail() {
  echo "FAIL: $*" >&2
  exit 1
}

# Assigned first, so that `set -e` stops the test when `docker info` fails. Inside `case` or `[`,
# the failure would go unnoticed, and the empty value would read as an unsupported architecture.
host_arch="$(docker info --format '{{.Architecture}}')"
[ -n "${host_arch}" ] || fail 'docker info reported no architecture.'
case "${host_arch}" in
  x86_64) arch='amd64' ;;
  aarch64) arch='arm64' ;;
  *)
    echo "Not run: mytool supports only amd64 and arm64 hosts, not ${host_arch}." >&2
    exit 77
    ;;
esac

stderr_file="$(mktemp)"
container=''
trap 'rm -f "${stderr_file}"; [ -z "${container}" ] || docker rm -f "${container}" >/dev/null' EXIT
container="$(docker run -d --label dev-container-feature-development.negative-test=mytool/unpublished_version \
  -v "${PWD}/src/mytool:/mnt/f:ro" debian:12 sleep infinity)"

status=0
docker exec -e VERSION=0.0.0-nonexistent "${container}" sh /mnt/f/install.sh 2>"${stderr_file}" || status=$?
cat "${stderr_file}" >&2

[ "${status}" -eq 1 ] || fail "expected exit status 1, got ${status}."
grep -qF "mytool: failed to download mytool_0.0.0-nonexistent_linux_${arch}.tar.gz (see curl's message above)." "${stderr_file}" ||
  fail 'the message about the failed download is missing.'
grep -qF "mytool: if that was a 404, version '0.0.0-nonexistent' may not be published for ${arch}." "${stderr_file}" ||
  fail 'the hint about an unpublished version is missing.'
docker exec "${container}" test ! -e /usr/local/bin/mytool ||
  fail '/usr/local/bin/mytool exists.'
