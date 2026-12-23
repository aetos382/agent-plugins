---
name: setup
description: This skill should be used when the user asks to "set up a .NET repository", "initialize a C# repository", "bring this .NET repo up to date with my conventions", "update .editorconfig and .gitattributes to the shared version", "apply the shared .NET repository settings", or runs /dotnet-repo:setup. Creates the root configuration files of a .NET repository that uses Aetos.Build.Sdk (.editorconfig, .gitattributes, .gitignore, NuGet.config, global.json, renovate.json, and others), or updates them to the current templates.
---

# Set up a .NET repository

Create the root configuration files of the current Git repository from the templates in `assets/`, or bring existing ones in line with them. The same steps serve a new repository and later updates.

The templates hold only what cannot be distributed as a package. Build settings and analyzer rules come from the MSBuild SDK [Aetos.Build.Sdk](https://github.com/aetos382/msbuild-sdks/blob/main/Sources/Aetos.Build.Sdk/README.md); never copy them into a repository.

Reply to the user in the language they use. This skill writes files in the working tree only. It never commits, pushes, or changes settings on GitHub; those steps are listed for the user at the end.

## 1. Survey

1. Determine the target repository: the one the user names, otherwise the one that contains the working directory. Run every command of this skill in its root (`git rev-parse --show-toplevel`). When there is no Git repository, or when the root ignores directories that hold other Git repositories and the user did not name the target, stop and ask which repository is meant.
2. Check for uncommitted changes with `git status --short`. When a destination file of section 3 has any, ask the user to commit or stash them first, so that the changes of this skill can be told apart.
3. List the project files: `git ls-files -co --exclude-standard -- '*.csproj' '*.fsproj' '*.vbproj'`.
4. Check the version of `Aetos.Build.Sdk` under `msbuild-sdks` in `global.json`. This skill supports **0.1.2 or later, below 0.2.0**.

   | Found | Do |
   |---|---|
   | A version in the range | Continue. |
   | An older version | Stop. Tell the user to update the SDK first. |
   | A newer version | Stop. Tell the user to update this plugin first, since its templates do not cover that SDK yet. |
   | No entry, and there are project files or a `Directory.Build.props` | Stop. Tell the user to adopt the SDK first, as its README describes. Finding which existing properties duplicate the SDK's is a decision for each repository, which this skill does not make. |
   | No entry, and neither project files nor a `Directory.Build.props` | Continue; the repository is new. |

5. Read every destination file of section 3 that exists. Look also for files with the same role whose names differ only in case or extension, such as `nuget.config`, `LICENSE.txt`, or `.github/dependabot.yaml`; treat such a file as the existing one and keep its name. Check whether `.github/workflows/actions.lock` exists, and whether there is a dev container: `.devcontainer/devcontainer.json`, `.devcontainer.json`, or `.devcontainer/<name>/devcontainer.json`.
6. When there are project files, run `dotnet build --no-incremental` in the root and record whether it succeeds and which warnings it reports, to compare with after the change. An incremental build leaves out the warnings of projects it does not compile again. Then run `git status --short` again: the build also restores, which can rewrite a `packages.lock.json` that was out of date. Report such a change to the user; it is not part of this skill's work.

## 2. Resolve template values

Resolve only the values that a file to be written needs. Never leave a placeholder in a written file.

| Placeholder | Value |
|---|---|
| `__DOTNET_SDK_VERSION__` | The highest version without a prerelease suffix in `dotnet --list-sdks` |
| `__AETOS_BUILD_SDK_VERSION__` | The highest version in the supported range: `dotnet package search Aetos.Build.Sdk --exact-match --source https://api.nuget.org/v3/index.json --format json` |
| `__GH_ACTIONS_LOCK_VERSION__` | The latest release of `github/gh-actions-lock`, as its tag: `gh release view -R github/gh-actions-lock --json tagName --jq .tagName` |
| `__YEAR__` | The current year |

## 3. Plan

| Template | Destination | When the destination exists |
|---|---|---|
| `assets/editorconfig` | `.editorconfig` | Merge |
| `assets/gitattributes` | `.gitattributes` | Merge |
| `assets/gitignore` | `.gitignore` | Merge |
| `assets/NuGet.config` | `NuGet.config` | Merge |
| `assets/global.template.json` | `global.json` | Merge |
| `assets/renovate.json` | `renovate.json` | Merge |
| `assets/dependabot-devcontainers.yml` | `.github/dependabot.yml`, only with a dev container | Merge |
| `assets/Directory.Build.props` | `Directory.Build.props` | Keep |
| `assets/Directory.Packages.props` | `Directory.Packages.props` | Keep |
| `assets/LICENSE-BSD-2-Clause-Patent.txt` | `LICENSE` | Keep |

For each destination, decide **Create** (it does not exist), **Update** (it exists and merging changes it), or **Keep** (it exists, and the table says so or merging changes nothing).

### Merging

- Add or correct what the template has.
- Keep what only the repository has, such as extra ignore patterns, package sources, `.editorconfig` sections, and spell checker settings. The exceptions are the retired lines and the rule for `.github/dependabot.yml` below.
- When the repository sets something the template also sets, but to another value, propose the template's value and point out the difference, since it may be deliberate. The user decides.
- Do not change a file only to reorder lines or adjust blank lines and comments. Order matters in `.editorconfig`, `.gitattributes`, `.gitignore`, and the `extends` of `renovate.json`, where the later entry wins: place added entries so that the repository's own still win.
- When an existing section or pattern matches the same files as one of the template under a different spelling, such as `[**/*{.,-}lock.json]`, merge into it instead of adding a second one.

Rules for single files:

- **`global.json`**: never change an existing version, neither `sdk.version` nor those in `msbuild-sdks`; Renovate updates them.
- **`NuGet.config`**: keep additional sources together with their mappings. With `packageSourceMapping`, a source without a mapping is never used; point it out, and do not change it.
- **`renovate.json`**: include `presets/devcontainer` in `extends` only when there is a dev container, and `constraints.ghActionsLock` only when `.github/workflows/actions.lock` exists. Keep an existing `ghActionsLock` version. When Renovate is configured in a file of another name (`.github/renovate.json`, `renovate.json5`, `.renovaterc`, and so on), write no `renovate.json`; tell the user to move the settings there first.
- **`.github/dependabot.yml`**: covers the `devcontainers` ecosystem only. The preset `presets/devcontainer` turns off Renovate's updates of the dev container's Features, because Renovate cannot update `devcontainer-lock.json`. Propose removing other ecosystems, which Renovate updates, and removing the whole file when there is no dev container.
- **`LICENSE`**: before creating it, confirm the license with the user. The SDK declares `BSD-2-Clause-Patent` in packages, so another license also needs `PackageLicenseFile` or `PackageLicenseExpression` in the projects.

### Retired lines

Earlier versions of these files contained the following. Propose replacing them with what the template has now. For a section, replace its header, add the properties it lacks, and keep the properties that only the repository has.

| File | Retired | Reason |
|---|---|---|
| `.editorconfig` | The section `[**/*{.-}lock.json]` | Braces without a comma are literal, so it matches no lock file. |
| `.editorconfig` | The section `[*-lock.json]` | It does not match `packages.lock.json`. |
| `.gitattributes` | `merge=ours` on the patterns for `*.lock.json` and `*-lock.json` | It needs a merge driver in the Git configuration, without which it has no effect; with one, it silently keeps one side of a lock file that both sides changed. `-merge` reports a conflict instead. |
| `.gitattributes` | `-text` on `*-lock.json` | Lock files are text; the first line of the template covers them. |

When no line of `.gitattributes` uses `merge=ours` after the change and `.gitconfig` still defines `[merge "ours"]`, mention that the definition is no longer used. Do not edit `.gitconfig`.

### Approval

Present the plan as a table (destination, action, summary of changes), followed by the full diff of every file to update. List separately the lines that only the repository has and that are kept. Wait for the user's approval before writing.

## 4. Apply

Write the approved files, then check them:

1. Search the written files for a leftover `__[A-Z_]+__`.
2. Run `dotnet --version` in the root, which fails when no installed SDK satisfies `global.json`.
3. Run `git check-attr merge linguist-generated -- packages.lock.json`, which prints `merge: unset` and `linguist-generated: true` unless the user chose to keep other attributes.
4. When there are project files, run `dotnet build --no-incremental` again and compare it with the build of the survey. Report new errors and warnings; do not suppress them. Run `git status --short` and report files that changed other than the approved ones.
5. When `.gitattributes` changed, run `git ls-files --eol` and look for files whose index has `i/crlf` or `i/mixed` although their attributes say `text`. When there are any, tell the user that `git add --renormalize .` will rewrite them, and that it belongs in a commit of its own.

## 5. Hand over the manual steps

Present the steps that apply as a checklist, with the owner and repository filled in:

1. **Renovate**: install the [Renovate GitHub App](https://github.com/apps/renovate) for the repository. It starts to open pull requests once `renovate.json` is on the default branch.
2. **Dependabot**: in Settings → Advanced Security, enable Dependabot alerts and disable Dependabot security updates. Renovate opens the pull requests for vulnerable dependencies.
3. **CI**: when no workflow calls it yet, add a job with `uses: aetos382/renovate-presets/.github/workflows/renovate-config.yml@main`, which validates `renovate.json`. This skill does not write workflows.
4. **Branch rules**, when the default branch is to be protected (Settings → Rules → Rulesets): require a pull request and the status checks of CI.
5. **Lock files**: when a merge or rebase reports a conflict in `packages.lock.json`, resolve the project files first and then run `dotnet restore --force-evaluate`, instead of editing the lock file.

Finally, suggest committing the changes on a topic branch and opening a pull request.
