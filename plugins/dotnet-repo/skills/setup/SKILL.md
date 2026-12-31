---
name: setup
description: This skill should be used when the user asks to "set up a .NET repository", "initialize a C# repository", "bring this .NET repo up to date with my conventions", "update .editorconfig and .gitattributes to the shared version", "apply the shared .NET repository settings", or runs /dotnet-repo:setup. Creates the root configuration files of a .NET repository that uses Aetos.Build.Sdk (.editorconfig, .gitattributes, .gitignore, NuGet.config, global.json, renovate.json, the CI workflow, the dev container, the Claude Code settings, and others), or updates them to the current templates.
---

# Set up a .NET repository

Create the configuration files, the CI workflow, and the dev container of the current Git repository from the templates in `assets/`, or bring existing ones in line with them. The same steps serve a new repository and later updates.

The templates hold only what cannot be distributed as a package. Build settings and analyzer rules come from the MSBuild SDK [Aetos.Build.Sdk](https://github.com/aetos382/msbuild-sdks/blob/main/Sources/Aetos.Build.Sdk/README.md); never copy them into a repository.

Reply to the user in the language they use. This skill writes files in the working tree only. It never commits, pushes, or changes settings on GitHub; those steps are listed for the user at the end.

## 1. Survey

1. Determine the target repository: the one the user names, otherwise the one that contains the working directory. Run every command of this skill in its root (`git rev-parse --show-toplevel`). When there is no Git repository, or when the root ignores directories that hold other Git repositories and the user did not name the target, stop and ask which repository is meant.
2. Check for uncommitted changes with `git status --short`. When a destination file of section 3 has any, ask the user to commit or stash them first, so that the changes of this skill can be told apart.
3. List the project files: `git ls-files -co --exclude-standard -- '*.csproj' '*.fsproj' '*.vbproj'`.
4. Check the version of `Aetos.Build.Sdk` under `msbuild-sdks` in `global.json`. This skill supports **0.3.0 or later, below 0.5.0**.

   | Found | Do |
   |---|---|
   | A version in the range | Continue. |
   | An older version | Stop. Tell the user to update the SDK first. |
   | A newer version | Stop. Tell the user to update this plugin first, since its templates do not cover that SDK yet. |
   | No entry, and there are project files or a `Directory.Build.props` | Stop. Tell the user to adopt the SDK first, as its README describes. Finding which existing properties duplicate the SDK's is a decision for each repository, which this skill does not make. |
   | No entry, and neither project files nor a `Directory.Build.props` | Continue; the repository is new. |

5. Read every destination file of section 3 that exists. Look also for files with the same role whose names differ only in case or extension, such as `nuget.config`, `LICENSE.txt`, or `.github/dependabot.yaml`; treat such a file as the existing one and keep its name. The existing CI workflow is the one that `grep -lE 'uses: aetos382/actions/dotnet-test@' .github/workflows/*` finds, whatever its name; when it finds none, note the workflows that build or test the projects in another way. Check whether `.github/workflows/actions.lock` exists, and whether there is a dev container: `.devcontainer/devcontainer.json`, `.devcontainer.json`, or `.devcontainer/<name>/devcontainer.json`.
6. When there are project files, run `dotnet build --no-incremental` in the root and record whether it succeeds and which warnings it reports, to compare with after the change. An incremental build leaves out the warnings of projects it does not compile again. Then run `git status --short` again: the build also restores, which can rewrite a `packages.lock.json` that was out of date, or create a missing one, since the SDK turns lock files on for executables, tests, and packages. Report such a change to the user; it is not part of this skill's work.

## 2. Resolve template values

Resolve only the values that a file to be written needs. Never leave a placeholder in a written file.

| Placeholder | Value |
|---|---|
| `__DOTNET_SDK_VERSION__` | The highest version without a prerelease suffix in `dotnet --list-sdks` |
| `__AETOS_BUILD_SDK_VERSION__` | The highest version in the supported range: `dotnet package search Aetos.Build.Sdk --exact-match --source https://api.nuget.org/v3/index.json --format json` |
| `__REPO__` | The name of the repository |
| `__MSTEST_SDK_VERSION__` | The highest version without a prerelease suffix: `dotnet package search MSTest.Sdk --exact-match --source https://api.nuget.org/v3/index.json --format json` |
| `__DEFAULT_BRANCH__` | The default branch: `gh repo view --json defaultBranchRef --jq .defaultBranchRef.name`. When there is no repository on GitHub yet, ask the user. |
| `__CHECKOUT_TAG__`, `__SETUP_DOTNET_TAG__` | The latest release of `actions/checkout` and of `actions/setup-dotnet`, as its tag, looked up as below |
| `__AETOS382_ACTIONS_TAG__` | The highest tag `vX.Y.Z` of `aetos382/actions`, which publishes tags but no releases: `git ls-remote --tags --refs https://github.com/aetos382/actions 'refs/tags/v*'` |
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
| `assets/ci.yml` | `.github/workflows/ci.yml`, or the existing CI workflow | Merge |
| `assets/dependabot-devcontainers.yml` | `.github/dependabot.yml` | Merge |
| `assets/gitconfig` | `.gitconfig` | Merge |
| `assets/githooks/block-commit-to-main.sh` | `.githooks/block-commit-to-main.sh` | Merge |
| `assets/claude/settings.json` | `.claude/settings.json` | Merge |
| `assets/claude/install-plugins.ps1` | `.claude/install-plugins.ps1` | Merge |
| `assets/devcontainer/*` | `.devcontainer/*` | Keep, when there is any dev container |
| None; an empty file | `devcontainer-lock.json`, next to `devcontainer.json` | Keep |
| `assets/Directory.Build.props` | `Directory.Build.props` | Keep |
| `assets/Directory.Packages.props` | `Directory.Packages.props` | Keep |
| `assets/LICENSE-BSD-2-Clause-Patent.txt` | `LICENSE` | Keep |

For each destination, decide **Create** (it does not exist), **Update** (it exists and merging changes it), or **Keep** (it exists, and the table says so or merging changes nothing).

### Merging

- Add or correct what the template has.
- Keep what only the repository has, such as extra ignore patterns, package sources, `.editorconfig` sections, and spell checker settings. The exception is the rule for `.github/dependabot.yml` below.
- When the repository sets something the template also sets, but to another value, propose the template's value and point out the difference, since it may be deliberate. The user decides.
- Do not change a file only to reorder lines or adjust blank lines and comments. Order matters in `.editorconfig`, `.gitattributes`, `.gitignore`, and the `extends` of `renovate.json`, where the later entry wins: place added entries so that the repository's own still win.
- When an existing section or pattern matches the same files as one of the template under a different spelling, such as `[**/*{.,-}lock.json]`, merge into it instead of adding a second one.

Rules for single files:

- **`global.json`**: never change an existing version, neither `sdk.version` nor those in `msbuild-sdks`; Renovate updates them. In a repository with project files, add `MSTest.Sdk` to `msbuild-sdks` only when a project uses that SDK without a version of its own. Set `sdk.rollForward` to `disable` instead of the template's value when `git grep --untracked -lE '"Microsoft\.(NET\.ILLink\.Tasks|DotNet\.ILCompiler)"' -- '*packages.lock.json'` finds a file. The .NET SDK adds these packages itself and decides their versions, so with another version of the .NET SDK the restore in CI fails with `NU1004`.
- **`NuGet.config`**: keep additional sources together with their mappings. With `packageSourceMapping`, a source without a mapping is never used; point it out, and do not change it.
- **`renovate.json`**: include `constraints.ghActionsLock` only when `.github/workflows/actions.lock` exists or this run creates it. Keep an existing `ghActionsLock` version. When Renovate is configured in a file of another name (`.github/renovate.json`, `renovate.json5`, `.renovaterc`, and so on), write no `renovate.json`; tell the user to move the settings there first.
- **`.github/dependabot.yml`**: covers the `devcontainers` ecosystem only. The preset `presets/devcontainer` turns off Renovate's updates of the dev container's Features, because Renovate cannot update `devcontainer-lock.json`. Propose removing other ecosystems, which Renovate updates.
- **`.gitconfig`**: the hooks are [config-based hooks](https://git-scm.com/docs/git-hook), which need Git 2.54 or later. When the repository manages hooks in another way, such as `core.hooksPath` or a tool of npm, point it out and write neither `.gitconfig` nor `.githooks/`.
- **`.claude/settings.json`**: keep additional plugins, permissions, and hooks. When a plugin of the template is set to `false`, leave it. Add `"roslyn-analyzer@aetos382": true` to `enabledPlugins` when a project sets `IsRoslynComponent`, or when the user says that the repository will hold analyzers or source generators; ask in a new repository.
- **`.devcontainer/`**: the template is for a repository without a dev container. Renovate and Dependabot update the versions in an existing one, and the rest is specific to the repository. In an existing one, only check that its creation commands add `.gitconfig` to `include.path` and run `.claude/install-plugins.ps1`, as `assets/devcontainer/post-create.sh` does, and propose adding what is missing.
- **`devcontainer-lock.json`**: create it as an empty file with `touch`, for example `touch .devcontainer/devcontainer-lock.json`, and never write its content. The dev container CLI fills in an empty lock file when it builds the container, but versions before 0.87.0, which GitHub Codespaces still uses, do not create a missing one. For a `.devcontainer.json` in the root, the name is `.devcontainer-lock.json`. When the command is denied, do not try another way; show the user the `touch` command to run.
- **CI workflow**: when no workflow calls `aetos382/actions/dotnet-test` but one builds or tests the projects in another way, write no `ci.yml`; point it out and let the user decide. In the existing CI workflow, never change the version of an action, which Renovate updates, and keep additional jobs, steps, and inputs. Leave out the `renovate-config` job when another workflow already calls `aetos382/renovate-presets/.github/workflows/renovate-config.yml`.
- **`LICENSE`**: before creating it, confirm the license with the user. The SDK declares `BSD-2-Clause-Patent` in packages, so another license also needs `PackageLicenseFile` or `PackageLicenseExpression` in the projects.

### Approval

Present the plan as a table (destination, action, summary of changes), followed by the full diff of every file to update. List separately the lines that only the repository has and that are kept. Wait for the user's approval before writing.

## 4. Apply

Write the approved files. When a workflow was created or its `uses` changed, run `gh actions-lock` in the root: it pins every action to its commit in `.github/workflows/actions.lock`. It needs the gh extension `github/gh-actions-lock`; when it is not installed, tell the user to install it with `gh extension install github/gh-actions-lock`, and never write `actions.lock` by hand. The lock file belongs in the same commit as the workflow.

Then check the files:

1. Search the written files for a leftover `__[A-Z_]+__`.
2. Run `dotnet --version` in the root, which fails when no installed SDK satisfies `global.json`.
3. Run `git check-attr merge linguist-generated -- packages.lock.json`, which prints `merge: unset` and `linguist-generated: true` unless the user chose to keep other attributes.
4. When there are project files, run `dotnet build --no-incremental` again and compare it with the build of the survey. Report new errors and warnings; do not suppress them. Run `git status --short` and report files that changed other than the approved ones.
5. When `.gitattributes` changed, run `git ls-files --eol` and look for files whose index has `i/crlf` or `i/mixed` although their attributes say `text`. When there are any, tell the user that `git add --renormalize .` will rewrite them, and that it belongs in a commit of its own.

## 5. Hand over the manual steps

Present the steps that apply as a checklist, with the owner and repository filled in:

1. **Renovate**: install the [Renovate GitHub App](https://github.com/apps/renovate) for the repository. It starts to open pull requests once `renovate.json` is on the default branch.
2. **Dependabot**: in Settings → Advanced Security, enable Dependabot alerts and disable Dependabot security updates. Renovate opens the pull requests for vulnerable dependencies.
3. **CI**: in a repository without projects, the `test` job of the CI workflow fails until there is a solution with a test project that has at least one test. For an analyzer or a source generator, `/dotnet-repo:add-project` creates them.
4. **Dev container**: after creating it, commit the empty `devcontainer-lock.json` with it. Then rebuild the container or create a new codespace, and commit the content that this writes to `devcontainer-lock.json`. Outside a dev container, run `git config set --append --local include.path ../.gitconfig` once to enable the hooks, and `pwsh .claude/install-plugins.ps1` to install the plugins.
5. **Branch rules**, when the default branch is to be protected (Settings → Rules → Rulesets): require a pull request and the status checks of CI.
6. **Lock files**: when a merge or rebase reports a conflict in `packages.lock.json`, resolve the project files first and then run `dotnet restore --force-evaluate`, instead of editing the lock file.

Finally, suggest committing the changes on a topic branch and opening a pull request.
