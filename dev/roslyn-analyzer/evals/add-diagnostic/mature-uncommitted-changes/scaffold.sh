#!/usr/bin/env bash
set -euo pipefail
bash "$(dirname "${BASH_SOURCE[0]}")/../../scaffold.sh" mature acme-analyzers

# A change of the user's, in a file that adding a diagnostic changes as well.
printf '\nWork in progress.\n' >> docs/rules/README.md
