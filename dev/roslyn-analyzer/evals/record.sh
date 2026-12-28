#!/usr/bin/env bash
# Records the state of the workspace in files for the graders, which cannot run commands. The prompt has the agent run
# this as its last step.
#
#   .eval/changes.txt  every path that differs from the initial state, committed or not, except new dotfiles at the
#                      root
#   .eval/sources.txt  every .cs and .resx file under src/, one after another
#   .eval/build.log    the build output; the last line is "clean build" when there was no error and no warning
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

# New dotfiles at the root are ignored by the .git/info/exclude that scaffold.sh writes: the sandbox of a run puts its
# own there, which are not the agent's.
{
  git diff --name-only refs/remotes/origin/main
  git ls-files --others --exclude-standard
} > .eval/changes.txt

find src -type f \( -name '*.cs' -o -name '*.resx' \) -exec cat {} + > .eval/sources.txt

export DOTNET_CLI_UI_LANGUAGE=en
result='clean build'
: > .eval/build.log
# Runs share the build servers of the machine, and one that another run started keeps using the temporary directory
# of that run.
for project in src/*/*.csproj; do
  dotnet build "${project}" --disable-build-servers --no-incremental -warnaserror >> .eval/build.log 2>&1 || result='failed build'
done
printf '%s\n' "${result}" | tee -a .eval/build.log
