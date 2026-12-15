#!/usr/bin/env bash
# Negative test: a version that was never released.
#
# The download fails, and install.sh exits with status 1, names the archive it tried and the
# architecture, and installs nothing. Covers the download failure in src/mytool/install.sh.
#
# The expected message names the architecture, so the test works it out from the Docker host and
# runs on every architecture the Feature is tested on.
set -euo pipefail

fail() {
  echo "FAIL: $*" >&2
  exit 1
}

case "$(docker info --format '{{.Architecture}}')" in
  x86_64) arch='amd64' ;;
  aarch64) arch='arm64' ;;
  *)
    echo "Not run: mytool supports only amd64 and arm64 hosts." >&2
    exit 77
    ;;
esac

container="$(docker run -d -v "${PWD}/src/mytool:/mnt/f:ro" debian:12 sleep infinity)"
stderr_file="$(mktemp)"
trap 'docker rm -f "${container}" >/dev/null; rm -f "${stderr_file}"' EXIT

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
