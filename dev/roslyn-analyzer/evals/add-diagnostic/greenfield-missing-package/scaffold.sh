#!/usr/bin/env bash
set -euo pipefail
bash "$(dirname "${BASH_SOURCE[0]}")/../../scaffold.sh" greenfield fabrikam-analyzers

# Nothing needs the package before there are resources, so the project still builds without it.
project=src/Fabrikam.Analyzers/Fabrikam.Analyzers.csproj
sed '/PackageReference Include="Microsoft.CodeAnalysis.ResxSourceGenerator"/d' "${project}" > "${project}.tmp"
mv "${project}.tmp" "${project}"
# Amended, since a commit of its own would tell the agent what is missing.
git commit --quiet --all --amend --no-edit
git update-ref refs/remotes/origin/main HEAD
