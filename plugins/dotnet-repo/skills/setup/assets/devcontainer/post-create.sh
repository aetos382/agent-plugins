#!/usr/bin/env bash
# Initializes the dev container or codespace. Running it again gives the same result.
set -euo pipefail

cd "$(dirname "$0")/.."

# Include the hook definitions (config-based hooks) of .gitconfig. Without this, no hook runs.
if ! git config get --local --all --fixed-value --value='../.gitconfig' 'include.path' >/dev/null; then
  git config set --append --local 'include.path' '../.gitconfig'
fi

# Install the marketplaces and plugins listed in .claude/settings.json.
pwsh -NoProfile -File .claude/install-plugins.ps1
