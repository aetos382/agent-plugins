#!/usr/bin/env bash
set -euo pipefail

branch="$(git branch --show-current)"
if [ "$branch" = '__DEFAULT_BRANCH__' ]; then
  echo 'Direct commits to __DEFAULT_BRANCH__ are not allowed. Please create a branch.' >&2
  exit 1
fi
