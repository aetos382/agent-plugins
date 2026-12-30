#!/usr/bin/env bash
# Installs development tools. Runs as updateContentCommand rather than postCreateCommand,
# so that a Codespaces prebuild includes the result.
set -euo pipefail

# The gh extension that updates .github/workflows/actions.lock.
# Keep it equal to constraints.ghActionsLock in renovate.json, which Renovate uses to update the lock file.
# renovate: datasource=github-releases depName=github/gh-actions-lock
GH_ACTIONS_LOCK_VERSION='__GH_ACTIONS_LOCK_VERSION__'

# gh needs a token even to list extensions. A codespace has one; a local dev container does not until `gh auth login`.
# Do not fail then, because a failure here also skips post-create.sh.
if ! gh auth token >/dev/null 2>&1; then
  echo 'update-content: skipped gh-actions-lock because gh is not signed in. Run "gh auth login", then "bash .devcontainer/update-content.sh".' >&2
  exit 0
fi

# `gh extension install` ignores --pin when the extension is already installed, so remove another version first.
installed="$(gh extension list | awk -F'\t' '$2 == "github/gh-actions-lock" { print $3 }')"
if [ "${installed}" != "${GH_ACTIONS_LOCK_VERSION}" ]; then
  if [ -n "${installed}" ]; then
    gh extension remove 'actions-lock'
  fi
  gh extension install 'github/gh-actions-lock' --pin "${GH_ACTIONS_LOCK_VERSION}"
fi
