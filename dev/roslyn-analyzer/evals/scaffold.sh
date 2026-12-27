#!/usr/bin/env bash
# Turns the empty workspace of a run into a clone of one fixture.
#
# Usage: scaffold.sh <fixture> <name of the GitHub repository>
set -euo pipefail

here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)

cp -R "${here}/fixtures/$1/." .

# The skill does not start with uncommitted changes, so .eval and the dotfiles that the sandbox of a run puts at the
# root are kept out of git status. This does not affect the dotfiles of the fixture, which are committed.
mkdir .eval
cp "${here}/record.sh" .eval/record.sh

git init --quiet --initial-branch main
git config user.name eval
git config user.email eval@example.invalid
git config commit.gpgsign false
git add --all -- . ':(top,exclude).eval'
printf '/.*\n' >> .git/info/exclude
git commit --quiet --message 'Initial state'

# The remote is where the skill gets the URL of a rule page from. Nothing is at the other end of it, so the
# remote-tracking branch, which record.sh compares with, is made by hand.
git remote add origin "https://github.com/aetos382/$2.git"
git update-ref refs/remotes/origin/main HEAD

# Without the SDK that the fixture asks for, stop here, where the message of dotnet is shown.
dotnet --version > /dev/null

# A fixture that does not build, or that builds with warnings, cannot say anything about the agent's edits.
bash .eval/record.sh
if ! grep --quiet '^clean build$' .eval/build.log; then
  # The result of claude plugin eval shows only the last 500 characters or so of stderr.
  sed -n -E '/: (error|warning) /{s/ \[[^]]*\]$//;p;}' .eval/build.log >&2
  echo "The fixture '$1' does not build without warnings." >&2
  exit 1
fi

# Left in place, the records would pass for the agent's when it never gets to run the script.
find .eval -type f ! -name record.sh -delete
