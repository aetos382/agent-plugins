---
name: init-repository
description: This skill should be used when the user asks to "set up a Dev Container Features repository", "initialize a feature collection", "add CI for my features", "bring this features repo up to date", or runs /dev-container-feature-development:init-repository. Creates the workflows, dev container, and repository files that the other skills of this plugin expect in a new repository, or updates them in a repository that this skill set up.
---

# Initialize a Dev Container Features repository

Set up the current Git repository as a collection of Dev Container Features published to ghcr.io, in the layout that the `new-feature`, `run-feature-tests`, and `release` skills expect, or bring a repository that this skill set up in line with the current templates. A repository that already has Features but no CI workflow was not set up by this skill: stop and tell the user (see "Survey").

The templates follow fixed conventions: Renovate with the shared presets of [aetos382/renovate-presets](https://github.com/aetos382/renovate-presets) updates the dependencies, Dependabot updates only the dev container's Features, and actions are referenced by tag and pinned in `.github/workflows/actions.lock` by [gh-actions-lock](https://github.com/github/gh-actions-lock). There is no alternative to choose.

Reply to the user in the language they use. This skill writes files in the working tree only. It never commits, pushes, or changes repository settings on GitHub; those steps are listed for the user at the end.

## 1. Survey

1. Confirm the working directory is the root of a Git repository (`git rev-parse --show-toplevel`).
2. Identify the repository: `gh repo view --json nameWithOwner,isInOrganization`. When `gh` is unavailable or the repository has no GitHub remote yet, ask the user for `<owner>/<repo>`.
3. Record what exists. Identify workflows as this table says:

   | Role | How to recognize it |
   |---|---|
   | CI | has a job whose `uses` is `aetos382/actions/.github/workflows/dev-container-features.yaml@<ref>`; this plugin manages that workflow |
   | Release | uses `devcontainers/action` with `publish-features: "true"` |

   The CI workflow is recognized by that `uses` alone: `grep -lF 'uses: aetos382/actions/.github/workflows/dev-container-features.yaml@' .github/workflows/*`. A workflow without it is not the CI workflow, even when it runs the same tests and checks. Leave those workflows and their aggregate jobs as they are.

   - **One workflow has it.** It is the CI workflow.
   - **Several have it.** Stop and tell the user which ones. This plugin manages exactly one.
   - **None has it.** The CI workflow is to be created. Do not look for a workflow that lost the `uses`: this skill works on the layout its templates create, and leaves a repository that drifted from it to the user. When `src/` already has a Feature (`src/*/devcontainer-feature.json`), the repository was not set up by this skill: stop and tell the user. Bringing such a repository into this layout (its tests, the architectures of each Feature, handwritten READMEs, workflows that run the same checks) is the user's work.

   Also check `.devcontainer/devcontainer.json`, `README.md`, `LICENSE`, `.gitattributes`, `renovate.json`, `.github/dependabot.yml`, and `.github/workflows/actions.lock`.

## 2. Resolve template values

The templates in `assets/` contain placeholders. Resolve them now; never leave a placeholder in a written file.

| Placeholder | Value |
|---|---|
| `__OWNER_REPO__` | `<owner>/<repo>` as GitHub displays it |
| `__NAMESPACE__` | `<owner>/<repo>` in lowercase |
| `__REPO__` | `<repo>` |
| `__CHECKOUT_TAG__` | Latest release of `actions/checkout`, as its tag: `gh release view -R actions/checkout --json tagName --jq .tagName` |
| `__DEVCONTAINERS_ACTION_TAG__` | Latest release of `devcontainers/action`, as its tag |
| `__AETOS382_ACTIONS_TAG__` | Highest tag `vX.Y.Z` of `aetos382/actions`, which publishes tags but no releases: `git ls-remote --tags --refs https://github.com/aetos382/actions 'refs/tags/v*'` |
| `__GH_ACTIONS_LOCK_VERSION__` | Latest release of `github/gh-actions-lock`, as its tag |
| `__DEVCONTAINER_CLI_VERSION__` | Latest version of `@devcontainers/cli` on npm, as `X.Y.Z`: `npm view @devcontainers/cli version` |
| `__DIND_MAJOR__`, `__GITHUB_CLI_MAJOR__`, `__NODE_MAJOR__` | Current major version of `docker-in-docker`, `github-cli`, `node` in `ghcr.io/devcontainers/features` |
| `__BASE_IMAGES__` | In a new CI workflow only: the base images the user chose (see "Supported platforms" in section 3), one per line, indented as the placeholder is |
| `__RUNNERS__` | In a new CI workflow only: the architectures the user chose, one `<architecture>: <runner label>` per line, indented as the placeholder is |

Actions are written with their tag; `gh actions-lock` pins each to its commit in `.github/workflows/actions.lock` (see "Apply").

Find a Feature's current major version with the release skill's script:

```bash
bash "${CLAUDE_PLUGIN_ROOT}/skills/release/scripts/published-tags.sh" --max-semver devcontainers/features/docker-in-docker
```

and take the part before the first dot.

## 3. Plan

Map each template to its destination:

| Template | Destination |
|---|---|
| `assets/workflows/ci.yaml` | `.github/workflows/ci.yaml` |
| `assets/workflows/release.yaml` | `.github/workflows/release.yaml` |
| `assets/devcontainer/devcontainer.json` | `.devcontainer/devcontainer.json` |
| `assets/README.md` | `README.md` |
| `assets/gitattributes` | `.gitattributes` |
| `assets/renovate.json` | `renovate.json` |
| `assets/dependabot-devcontainers.yml` | `.github/dependabot.yml` |

Dependabot updates only the dev container's Features. Renovate cannot update `devcontainer-lock.json`, so the shared preset `presets/devcontainer` disables Renovate's updates of them; without the Dependabot file, nothing would update the Features.

Also create empty `src/` and `test/` directories only when the user will add a Feature right away; Git does not track empty directories.

For each destination, decide:

- **Create** when neither the file nor a workflow with the same role exists.
- **Update** when a file with the same role exists. Keep its file name (for example an existing `release.yml`). Merge the template's substance into it rather than replacing it: preserve jobs, steps, Features, and settings the template does not have, and explain each change. The CI workflow is the exception: it is replaced, as described below. The substance to carry over is:
  - Release workflow: publishing only, without `generate-docs` and without a step that commits the generated `README.md` files or opens a pull request for them; runs only on the default branch, one at a time. Remove `generate-docs` and such a step from an existing release workflow, and the `pull-requests: write` permission when nothing else in it needs that. Each `README.md` is generated and committed with the change that affects it instead, and the CI workflow's `readme` job checks it. When the existing release workflow sets the `features-namespace` input of `devcontainers/action`, stop and tell the user: the READMEs are generated for the namespace `<owner>/<repo>`, so they would name packages that are not published, and moving the Features to that namespace changes where they are published, which is the user's decision.
  - Actions referenced by tag, not by commit SHA, and pinned in `.github/workflows/actions.lock`.
  - `renovate.json`: extends the two shared presets, has `constraints.ghActionsLock`, and has the entry of `customManagers` that updates the `devcontainer-cli-version` line of the CI workflow. Keep the repository's own settings, such as other custom managers and package rules.
  - `.github/dependabot.yml`: covers the `devcontainers` ecosystem only. Remove other ecosystems, which Renovate updates; both would open pull requests for the same update.
- **Keep** when the existing file already satisfies the template.

The CI workflow is the one found in the survey. This skill never turns another workflow into the CI workflow, and never moves jobs out of one: when the survey found none, it creates `.github/workflows/ci.yaml` from the template, next to whatever workflows exist. When another workflow already has that file name, or has the `name` `CI`, stop and tell the user which one; renaming it is the user's decision.

The CI workflow belongs to this plugin. It calls the reusable workflow, which lists the Features under `src/` and tests each, so it needs no change when a Feature is added, and its aggregate job `ci-passed` turns every other job into one check. Write the template over the whole existing CI workflow, keeping its file name, and carry over the lines of `base-images` and `runners`, as "Supported platforms" below says. When those lines cannot be read, for a reason that "Where a repository's platforms are defined" in `${CLAUDE_PLUGIN_ROOT}/skills/feature-authoring/references/supported-platforms.md` names, stop and tell the user. In the plan, show the diff against the template, and say that whatever the template does not have, such as jobs the repository added, is removed; jobs of the repository's own belong in another workflow. Name the checks of the jobs that the replacement removes, and say that branch rules requiring any of them must be changed before the pull request can be merged; changing them is the user's step.

Branch rules refer to the aggregate job by its check name `ci-passed`. When a workflow other than the CI workflow has a job whose check would also be named `ci-passed` (a job with the ID `ci-passed` and no `name`, or a job with `name: ci-passed`), stop and tell the user which one, whether the CI workflow is to be created or updated: two checks of one name make a required check ambiguous. Aggregate jobs of other workflows are the repository's own: do not rename, merge, or change them.

**Supported platforms.** The lines of `base-images` and the architectures of `runners` in the `with` of the CI workflow's `features` job are the base images and architectures that the repository supports (see `${CLAUDE_PLUGIN_ROOT}/skills/feature-authoring/references/supported-platforms.md`). They belong to the repository:

- **A new CI workflow** gets the lists the user chooses now; the template has none. Check what upstream publishes and propose the lists as "Choosing a repository's lists" in `supported-platforms.md` describes. Then ask with `AskUserQuestion` which Debian releases and which Ubuntu releases to test, offering the proposed ones first; the `mcr.microsoft.com/devcontainers/base` images follow from the Ubuntu releases chosen, as that section says. Present the proposed architectures and their runners and use them unless the user wants others, for example a self-hosted runner: the labels GitHub offers leave little to choose. Check whatever the user names instead as that section describes.
- **An existing one** keeps its lines, in their order. Never add, remove, or replace a base image, an architecture, or a runner, and never drop a digest pinned to an image.
- In the plan, note any principle of `supported-platforms.md` that the existing lists break, among those that can be checked from the lists alone, as listed at the end of its "Principles", and say that the user can change the lists separately, as "Changing a repository's lists" in that file describes. Do not fix these as part of this plan.

Each Feature lists the architectures it is tested on in `test/<id>/architectures.json`, a JSON array such as `["amd64", "arm64"]`, and `test/_global/architectures.json` lists those of the global scenarios when `test/_global/scenarios.json` exists. CI fails a Feature without the file. A new repository has no Features yet; the `new-feature` skill writes the file of each. In a repository that this skill set up, keep the files as they are: this skill does not change the architectures a Feature is tested on, because that change also belongs in the Feature's `install.sh` and `NOTES.md`; the "Architectures and CI" section of the `feature-testing` skill covers it. When an existing file leaves out an architecture of `runners`, list the file and the architecture in the plan as information, so that the user can decide separately whether to extend the Feature. When an existing file names an architecture that is not in `runners`, report it: CI fails that Feature.

Every Feature, and the global scenarios when `test/_global/scenarios.json` exists, must already have the file: a repository the CI workflow tests is laid out that way. When one does not, the repository does not fit the layout this skill works on. Stop, name the Features (or `test/_global`) without the file, and tell the user to write it as the "Architectures and CI" section of the `feature-testing` skill describes, then run this skill again. Do not propose the architectures here.

`README.md` in an existing repository: add only what is missing, typically the Features table. Fill the table with one row per Feature, using `name` or `id` linked to `src/<id>` and `description` from its `devcontainer-feature.json`.

When `LICENSE` is missing, ask which license to use; the Features' `licenseURL` points to it.

`src/<id>/README.md` of each existing Feature is generated again with the CLI version of the updated CI workflow (see "Apply"); include this in the plan.

Present the plan as a table (destination, action, summary of changes) and wait for the user's approval. Show the full diff for every updated file before writing it.

## 4. Apply

Write the approved files. Then check them:

- `jq empty` on every JSON file written.
- `actionlint` on the workflows, when it is installed.
- Run `gh actions-lock` from the repository root, which pins every action to its commit in `.github/workflows/actions.lock` and writes the full tag of each into the workflows. Run it again whenever a workflow is changed later. It needs the gh extension `github/gh-actions-lock`; when it is not installed, tell the user to install it with `gh extension install github/gh-actions-lock`, and do not write `actions.lock` by hand. The lockfile belongs in the same commit or pull request as the workflows.
- For existing Features, confirm that each `test/<id>/test.sh` exists and each `test/<id>/scenarios.json` has at least one scenario, since the CI workflow tests every Feature under `src/` and fails one without them. Confirm the same of `test/_global/scenarios.json` when it exists. List any that are missing or have no scenario, and offer the `feature-testing` skill.
- For existing Features, once the CI workflow is written, run `bash "${CLAUDE_PLUGIN_ROOT}/skills/feature-authoring/scripts/generate-readmes.sh" --check`. On exit 1, show the user the diffs and the missing READMEs it prints, wait for approval, then run the script without `--check` and list the `README.md` files it creates or changes. They belong in the same commit or pull request as the CI workflow, whose `readme` job fails otherwise. On exit 2, report its message.
- Confirm that exactly one workflow has a job whose `uses` is `aetos382/actions/.github/workflows/dev-container-features.yaml@<ref>`. The reusable workflow checks the lists, the Feature ID, the Feature's test files, and its `architectures.json` when it runs.
- When the directory of an existing Feature has a name that the reusable workflow rejects as an ID, anything other than lowercase letters and digits in groups separated by a single `.`, `_`, or `-`, point it out and suggest renaming the Feature.

## 5. Hand over the manual steps

These need repository admin rights or are deliberately left to the user. Present them as a checklist, filling in the owner and repository:

1. **Branch rules**, when the default branch is to be protected (Settings → Rules → Rulesets): require a pull request, and as the required status check name the aggregate job `ci-passed` of the CI workflow instead of single jobs. It fails when any job it needs does, and its name stays the same when a Feature is added. A workflow whose aggregate job is required must not skip runs with a `paths` or `branches` filter on `pull_request`: a run that is skipped never reports the check, and the pull request stays blocked. No job of another workflow may report a check of the same name, since two checks of one name make the required check ambiguous.
2. **Claude Code approvals**: to have Claude Code ask before merging and releasing even in auto mode, add to the repository's `.claude/settings.json`:

   ```json
   {
     "permissions": {
       "ask": [
         "Bash(gh pr merge *)",
         "Bash(gh workflow run *)"
       ]
     }
   }
   ```

   The `release` skill detects these rules and then does not ask a second time in chat.
3. **Renovate**: install the [Renovate GitHub App](https://github.com/apps/renovate) for the repository. Renovate opens pull requests for vulnerable dependencies from Dependabot alerts, so in Settings → Advanced Security enable Dependabot alerts and disable Dependabot security updates; otherwise both open a pull request for the same fix.
4. **Codespaces**: when creating a Codespace, approve the requested Actions write permission, which `gh workflow run` needs.
5. **After the first release**: ghcr.io creates packages private. Make each one public at `https://github.com/<users|orgs>/<owner>/packages/container/<repo>%2F<id>/settings`. The `release` skill reminds about this too.

Finally, suggest committing the changes on a topic branch and opening a pull request, and offer the `new-feature` skill when `src/` is empty.
