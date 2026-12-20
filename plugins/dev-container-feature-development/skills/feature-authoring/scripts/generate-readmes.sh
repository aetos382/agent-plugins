#!/usr/bin/env bash
# Generates `src/<id>/README.md` of every Feature with the devcontainer CLI version that the CI
# workflow pins, so that the result is what the CI workflow's `readme` job expects.
#
# Usage: generate-readmes.sh [--check]
#
#   Run anywhere inside the repository; the script works from its root.
#   Without options, the READMEs in the working tree are replaced only after the CLI has generated
#   all of them, so a failure to generate them changes nothing.
#   --check  Write nothing, and print a diff for every README that differs from the generated one or
#            is missing.
#
# Exit status:
#   0  The READMEs were written, or with `--check`, every README is up to date.
#   1  With `--check`: at least one README differs or is missing.
#   2  Anything else: missing commands, no CI workflow, no pinned version, or a README that the CLI
#      did not generate.
set -euo pipefail

fail() {
  echo "generate-readmes.sh: $*" >&2
  exit 2
}

for command in git gh npx diff; do
  if ! command -v "${command}" >/dev/null 2>&1; then
    fail "'${command}' is required but not installed."
  fi
done

check=''
if [ "${1:-}" = '--check' ]; then
  check='1'
  shift
fi
if [ "$#" -ne 0 ]; then
  echo 'usage: generate-readmes.sh [--check]' >&2
  exit 2
fi

root="$(git rev-parse --show-toplevel)" || fail 'not inside a Git repository.'
cd "${root}"

# The CI workflow is recognized by the reusable workflow it calls, as everywhere else in this plugin.
reusable='uses: aetos382/actions/.github/workflows/dev-container-features.yaml@'
workflows="$(grep -lF "${reusable}" .github/workflows/* 2>/dev/null || true)"
if [ -z "${workflows}" ]; then
  fail "no workflow has a job with '${reusable}<ref>'. Run the init-repository skill first."
fi
if [ "$(printf '%s\n' "${workflows}" | wc -l)" -ne 1 ]; then
  fail "several workflows have a job with '${reusable}<ref>':
${workflows}"
fi
workflow="${workflows}"

version="$(sed -n 's/^      devcontainer-cli-version: "\([0-9][0-9]*\.[0-9][0-9]*\.[0-9][0-9]*\)"$/\1/p' "${workflow}")"
if [ -z "${version}" ] || [ "$(printf '%s\n' "${version}" | wc -l)" -ne 1 ]; then
  fail "${workflow} does not pin the devcontainer CLI as a single line '      devcontainer-cli-version: \"X.Y.Z\"' under the with of its features job."
fi

# The same values as the `readme` job of the reusable workflow, which takes them from
# `GITHUB_REPOSITORY` and `GITHUB_REPOSITORY_OWNER`.
owner_repo="$(gh repo view --json nameWithOwner --jq .nameWithOwner)" ||
  fail 'could not read the repository name with gh.'
owner="${owner_repo%%/*}"
repo="${owner_repo#*/}"
namespace="$(printf '%s' "${owner_repo}" | tr '[:upper:]' '[:lower:]')"

features=()
for json in src/*/devcontainer-feature.json; do
  [ -e "${json}" ] || continue
  features+=("${json%/devcontainer-feature.json}")
done
if [ "${#features[@]}" -eq 0 ]; then
  echo 'No Features yet.'
  exit 0
fi

# Generates into <folder>/src. Existing READMEs are removed first, so that a Feature the CLI skips
# (it only logs an error for a `devcontainer-feature.json` in which it finds no `id`) shows up as
# missing instead of keeping its old README.
generate() {
  rm -f -- "$1"/src/*/README.md || fail "could not remove the old READMEs from the temporary copy."
  # `--project-folder` is the folder that holds the Feature directories, despite its help text, which
  # says the folder that holds `src`: given the repository root, the CLI looks for
  # `devcontainer-feature.json` directly in `src` and generates nothing (CLI 0.93.0). The CLI logs to
  # stdout; keep it off this script's output, which is the diff in `--check` mode. The CLI writes
  # the folder as given into the link to each `devcontainer-feature.json`, so it runs from <folder>
  # and gets the relative `src`, as the CI workflow's `readme` job does. A failure of `npx` or the
  # CLI (no network, a version missing from npm) exits 2, so that `--check` never reports it as an
  # out-of-date README. `set -e` does not apply on the left of `||`, so the commands are chained.
  (
    cd "$1" &&
      npx --yes "@devcontainers/cli@${version}" features generate-docs \
        --project-folder src \
        --namespace "${namespace}" \
        --github-owner "${owner}" \
        --github-repo "${repo}" >&2
  ) || fail "devcontainer CLI ${version} failed to generate the READMEs (see the messages above)."
}

# Both modes generate into a temporary copy of `src/`, so that a failure leaves the working tree as it
# was. Only when the CLI has generated the README of every Feature does the script go on.
tmp="$(mktemp -d)" || fail 'could not create a temporary directory.'
trap 'rm -rf -- "${tmp}"' EXIT
cp -R src "${tmp}/src" || fail 'could not copy src to the temporary directory.'
generate "${tmp}"
for feature in "${features[@]}"; do
  [ -e "${tmp}/${feature}/README.md" ] || fail "the CLI did not generate ${feature}/README.md."
done

if [ -z "${check}" ]; then
  # Removing every README first, as the CI workflow's `readme` job does, also drops the README of a
  # Feature that no longer has a `devcontainer-feature.json`.
  rm -f -- src/*/README.md || fail 'could not remove the old READMEs.'
  for feature in "${features[@]}"; do
    cp -- "${tmp}/${feature}/README.md" "${feature}/README.md" ||
      fail "could not write ${feature}/README.md."
  done
  git status --short -- 'src/*/README.md'
  exit 0
fi

status=0
for feature in "${features[@]}"; do
  generated="${tmp}/${feature}/README.md"
  if [ ! -e "${feature}/README.md" ]; then
    echo "${feature}/README.md is missing."
    status=1
    continue
  fi
  # `diff` exits 1 when the files differ, and 2 or more when it could not compare them.
  result=0
  diff -u --label "${feature}/README.md" --label "${feature}/README.md (generated)" \
    "${feature}/README.md" "${generated}" || result=$?
  case "${result}" in
    0) ;;
    1) status=1 ;;
    *) fail "could not compare ${feature}/README.md with the generated one." ;;
  esac
done
exit "${status}"
