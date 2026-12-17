---
name: init-repository
description: This skill should be used when the user asks to "set up a Dev Container Features repository", "initialize a feature collection", "add CI for my features", "retrofit the release workflow", "bring this features repo up to date", or runs /dev-container-feature-development:init-repository. Creates or updates the workflows, dev container, and repository files that the other skills of this plugin expect, in a new or an existing repository.
---

# Initialize a Dev Container Features repository

Set up the current Git repository as a collection of Dev Container Features published to ghcr.io, or bring an existing collection in line with the layout that the `new-feature`, `run-feature-tests`, and `release` skills expect. Works on empty repositories and on repositories that already contain Features.

Reply to the user in the language they use. This skill writes files in the working tree only. It never commits, pushes, or changes repository settings on GitHub; those steps are listed for the user at the end.

## 1. Survey

1. Confirm the working directory is the root of a Git repository (`git rev-parse --show-toplevel`).
2. Identify the repository: `gh repo view --json nameWithOwner,isInOrganization`. When `gh` is unavailable or the repository has no GitHub remote yet, ask the user for `<owner>/<repo>`.
3. Record what exists. Identify workflows as this table says:

   | Role | How to recognize it |
   |---|---|
   | CI | has the line `# dev-container-feature-development: ci`; this plugin manages that workflow |
   | Reusable test | the file `.github/workflows/test-feature.yaml`, which the CI workflow calls by that path; this plugin's only when the CI workflow exists (see below) |
   | Release | uses `devcontainers/action` with `publish-features: "true"` |

   The CI workflow is recognized by that line alone: `grep -lxF '# dev-container-feature-development: ci' .github/workflows/*`. A workflow without it is not the CI workflow, even when it runs the same tests and checks. Leave those workflows and their aggregate jobs as they are. Record the ones that start on `push` or `pull_request` and run `devcontainer features test` or call a reusable workflow that does, use `devcontainers/action` with `validate-only: "true"`, or run `shellcheck`: they duplicate the CI workflow.

   - **One workflow has the line.** It is the CI workflow.
   - **Several have it.** Stop and tell the user which ones. This plugin manages exactly one.
   - **None has it.** The CI workflow is to be created. Do not look for a workflow that lost the line: this skill works on the layout its templates create, and leaves a repository that drifted from it to the user.

   Whether `.github/workflows/test-feature.yaml` belongs to this plugin follows from the CI workflow, which calls it by that path:

   - **The CI workflow exists.** The file is this plugin's reusable test workflow. When it is missing, the repository's lists of supported platforms cannot be read: stop and tell the user, rather than creating the file with new lists.
   - **There is no CI workflow, and the file exists.** It is not this plugin's, whatever it contains. Stop and tell the user, as for a workflow that already has the file name `ci.yaml` (see "Plan"); renaming it is the user's decision.

   A workflow under any other name is never this plugin's reusable test workflow, even when it starts only on `workflow_call` and runs `devcontainer features test`. Leave it as it is.

   Also check `src/*/devcontainer-feature.json`, `test/*/`, `.devcontainer/devcontainer.json`, `README.md`, `LICENSE`, and `.gitattributes`.
4. Record how dependencies are updated: `.github/dependabot.yml`, and a Renovate configuration in any of the locations Renovate reads (`renovate.json`, `renovate.json5`, `.github/renovate.json`, `.github/renovate.json5`, `.gitlab/renovate.json`, `.gitlab/renovate.json5`, `.renovaterc`, `.renovaterc.json`, `.renovaterc.json5`, or a `renovate` key in `package.json`).

## 2. Choose the dependency updater

Dependabot or Renovate keeps the pinned actions and the dev container's Features up to date. Decide which one in this order, and stop at the first rule that applies:

1. **The repository already uses one.** Keep it and do not add the other. A `dependabot.yml` that covers only the `devcontainers` ecosystem next to a Renovate configuration counts as Renovate.
2. **The user's instructions name one**, for example in `CLAUDE.md` or memory. Follow them, including any shared Renovate preset they name.
3. **Otherwise, ask** with `AskUserQuestion`. Recommend Dependabot: it is built into GitHub and needs no app installation. Offer Renovate in case the user already runs it elsewhere.

## 3. Resolve template values

The templates in `assets/` contain placeholders. Resolve them now; never leave a placeholder in a written file.

| Placeholder | Value |
|---|---|
| `__OWNER_REPO__` | `<owner>/<repo>` as GitHub displays it |
| `__NAMESPACE__` | `<owner>/<repo>` in lowercase |
| `__REPO__` | `<repo>` |
| `__CHECKOUT_REF__` | Latest release of `actions/checkout`, as `<sha> # <tag>` |
| `__DEVCONTAINERS_ACTION_REF__` | Latest release of `devcontainers/action`, as `<sha> # <tag>` |
| `__DEVCONTAINER_CLI_VERSION__` | Latest version of `@devcontainers/cli` on npm, as `X.Y.Z`: `npm view @devcontainers/cli version` |
| `__DIND_MAJOR__`, `__GITHUB_CLI_MAJOR__`, `__NODE_MAJOR__` | Current major version of `docker-in-docker`, `github-cli`, `node` in `ghcr.io/devcontainers/features` |
| `__BASE_IMAGES__` | In a new `test-feature.yaml` only: the base images the user chose (see "Supported platforms" in section 4), one list item each in place of the item with the placeholder |
| `__RUNNERS__` | In a new `test-feature.yaml` only: the architectures the user chose, as a JSON object that maps each to its runner, one key per line, indented as the placeholder is |

Pin actions to the commit of their latest release. Resolve the tag, then the commit it points to:

```bash
tag="$(gh release view -R actions/checkout --json tagName --jq .tagName)"
git ls-remote https://github.com/actions/checkout "refs/tags/${tag}" "refs/tags/${tag}^{}"
```

When two lines come back, the tag is annotated: use the SHA on the `^{}` line, which is the commit.

Find a Feature's current major version with the release skill's script:

```bash
bash "${CLAUDE_PLUGIN_ROOT}/skills/release/scripts/published-tags.sh" --max-semver devcontainers/features/docker-in-docker
```

and take the part before the first dot.

## 4. Plan

Map each template to its destination:

| Template | Destination |
|---|---|
| `assets/workflows/ci.yaml` | `.github/workflows/ci.yaml` |
| `assets/workflows/test-feature.yaml` | `.github/workflows/test-feature.yaml` |
| `assets/workflows/release.yaml` | `.github/workflows/release.yaml` |
| `assets/devcontainer/devcontainer.json` | `.devcontainer/devcontainer.json` |
| `assets/README.md` | `README.md` |
| `assets/gitattributes` | `.gitattributes` |

Add the templates for the chosen dependency updater:

| Updater | Template | Destination |
|---|---|---|
| Dependabot | `assets/dependabot.yml` | `.github/dependabot.yml` |
| Renovate | `assets/renovate.json` | `renovate.json` |
| Renovate | `assets/dependabot-devcontainers.yml` | `.github/dependabot.yml` |

With Renovate, Dependabot still updates the dev container's Features. Renovate cannot update `devcontainer-lock.json`, so `renovate.json` disables its `devcontainer` manager and leaves that ecosystem to Dependabot; without the Dependabot file, nothing would update the Features. When the user named a shared Renovate preset, extend it in `renovate.json` instead of `config:recommended`, and keep only the settings the preset does not already provide.

Also create empty `src/` and `test/` directories only when the user will add a Feature right away; Git does not track empty directories.

For each destination, decide:

- **Create** when neither the file nor a workflow with the same role exists.
- **Update** when a file with the same role exists. Keep its file name (for example an existing `release.yml`). Merge the template's substance into it rather than replacing it: preserve jobs, steps, Features, and settings the template does not have, and explain each change. The CI workflow and `test-feature.yaml` are the exceptions: they are replaced, as described below. The substance to carry over is:
  - Release workflow: publishing only, without `generate-docs` and without a step that commits the generated `README.md` files or opens a pull request for them; runs only on the default branch, one at a time. Remove `generate-docs` and such a step from an existing release workflow, and the `pull-requests: write` permission when nothing else in it needs that. Each `README.md` is generated and committed with the change that affects it instead, and the CI workflow's `readme` job checks it. When the existing release workflow sets the `features-namespace` input of `devcontainers/action`, stop and tell the user: the READMEs are generated for the namespace `<owner>/<repo>`, so they would name packages that are not published, and moving the Features to that namespace changes where they are published, which is the user's decision.
  - Actions pinned to commit SHAs with the tag in a comment.
  - Dependency updates: GitHub Actions and the dev container's Features are both covered, and with Renovate, so is the `DEVCONTAINER_CLI_VERSION` line of the CI workflow, by the entry of `customManagers` in `assets/renovate.json`. With an existing Renovate configuration, check what it covers instead of rewriting it, and propose only the missing pieces, that entry included when nothing updates the line; Dependabot cannot update it. When the configuration extends a shared preset, ask the user whether a missing piece belongs in the preset or in `renovate.json`.
- **Keep** when the existing file already satisfies the template.

The CI workflow is the one found in the survey. This skill never turns another workflow into the CI workflow, and never moves jobs out of one: when the survey found none, it creates `.github/workflows/ci.yaml` from the template, next to whatever workflows exist. When a workflow without the line already has that file name, or has the `name` `CI`, stop and tell the user which one; renaming it is the user's decision. In the plan, name the workflows recorded in the survey that duplicate the new CI workflow, and say that both will run until the user removes the old ones. This skill does not remove or change them.

The CI workflow belongs to this plugin. It lists the Features under `src/` and tests each with `test-feature.yaml`, so it needs no change when a Feature is added, and its aggregate job `ci-passed` turns every other job into one check. Write the template over the whole existing CI workflow, keeping its file name. In the plan, show the diff against the template, and say that whatever the template does not have, such as jobs the repository added, is removed; jobs of the repository's own belong in another workflow. Name the checks of the jobs that the replacement removes, and say that branch rules requiring any of them must be changed before the pull request can be merged; changing them is the user's step.

Branch rules refer to the aggregate job by its check name `ci-passed`. When a workflow other than the CI workflow has a job whose check would also be named `ci-passed` (a job with the ID `ci-passed` and no `name`, or a job with `name: ci-passed`), stop and tell the user which one, whether the CI workflow is to be created or updated: two checks of one name make a required check ambiguous. Aggregate jobs of other workflows are the repository's own: do not rename, merge, or change them.

`test-feature.yaml` belongs to this plugin too, except for the repository's lists of supported platforms. Write the template over the whole existing file, and carry over the entries of `baseImage` and `RUNNERS` and the comment lines the repository added above `RUNNERS`, as "Supported platforms" below says. When those entries cannot be read (the file missing, `baseImage` missing or not a plain list of strings, `RUNNERS` missing or not a JSON object whose values are strings), stop and tell the user. In the plan, show the diff against the template, and say that whatever else the template does not have is removed.

**Supported platforms.** The `baseImage` matrix and the keys of `RUNNERS` in `test-feature.yaml` are the base images and architectures that the repository supports (see `${CLAUDE_PLUGIN_ROOT}/skills/feature-authoring/references/supported-platforms.md`). They belong to the repository:

- **A new `test-feature.yaml`**, written only together with a new CI workflow, gets the lists the user chooses now; the template has none. Check what upstream publishes and propose the lists as "Choosing a repository's lists" in `supported-platforms.md` describes. Then ask with `AskUserQuestion` which Debian releases and which Ubuntu releases to test, offering the proposed ones first; the `mcr.microsoft.com/devcontainers/base` images follow from the Ubuntu releases chosen, as that section says. Present the proposed architectures and their runners and use them unless the user wants others, for example a self-hosted runner: the labels GitHub offers leave little to choose. Check whatever the user names instead as that section describes.
- **An existing one** keeps its entries, in its order. Never add, remove, or replace a base image, an architecture, or a runner, and never drop a digest pinned to an image. Keep any comment lines the repository added above `RUNNERS`: when the comments there are updated from the template, put those lines after the template's comments, directly above `RUNNERS`.
- In the plan, note any principle of `supported-platforms.md` that the existing lists break, among those that can be checked from the lists alone, as listed at the end of its "Principles", and say that the user can change the lists separately, as "Changing a repository's lists" in that file describes. Do not fix these as part of this plan.

The architectures that the rest of this section calls supported are the keys of `RUNNERS` in the repository's `test-feature.yaml` after this plan: the existing ones, or the ones chosen for a new file.

Each Feature lists the architectures it is tested on in `test/<id>/architectures.json`, a JSON array such as `["amd64", "arm64"]`, and `test/_global/architectures.json` lists those of the global scenarios when `test/_global/scenarios.json` exists. `test-feature.yaml` fails a Feature without the file. Keep existing files as they are: this skill does not change the architectures a Feature is tested on, because that change also belongs in the Feature's `install.sh` and `NOTES.md`; the "Architectures and CI" section of the `feature-testing` skill covers it. When an existing file leaves out a supported architecture, list the file and the architecture in the plan as information, so that the user can decide separately whether to extend the Feature. When an existing file names an architecture that is not supported, report it: `test-feature.yaml` fails that Feature.

When the CI workflow exists, every Feature, and the global scenarios when `test/_global/scenarios.json` exists, must already have the file: a repository the CI workflow tests is laid out that way. When one does not, the repository does not fit the layout this skill works on. Stop, name the Features (or `test/_global`) without the file, and tell the user to write it as the "Architectures and CI" section of the `feature-testing` skill describes, then run this skill again. Do not propose the architectures here.

When there is no CI workflow yet, plan the file for each Feature without one. Propose its architectures from the supported architectures, narrowed by what the Feature can install on each:

- When `install.sh` branches on `uname -m`, keep the supported architectures that the branches accept, and point out any that they reject, since the Feature is then not tested on it.
- When it does not branch, the Feature is architecture-independent as far as the script goes; start from all supported architectures.
- Either way, check that what the Feature installs exists for each proposed architecture, as the `new-feature` skill does: the upstream's release assets for a download, or the package's architectures for an apt repository, since a third-party repository may publish amd64 only. Leave out an architecture only when that check shows it has no build, and say which check that was.

For a new `test/_global/architectures.json`, propose the architectures common to the Features its scenarios use. When the existing workflows did not run a Feature on an architecture that its new file lists, note that the first run there may still fail.

The CI workflow, the reusable workflow, and the new `architectures.json` files must land in the same commit or pull request: the CI workflow calls the reusable one, which reads those files.

`README.md` in an existing repository: add only what is missing, typically the Features table. Fill the table with one row per Feature, using `name` or `id` linked to `src/<id>` and `description` from its `devcontainer-feature.json`.

When `LICENSE` is missing, ask which license to use; the Features' `licenseURL` points to it.

`src/<id>/README.md` of each existing Feature is replaced by the one generated from its `devcontainer-feature.json` and `NOTES.md`, or created when there is none; include this in the plan. A README without the line `_Note: This file was auto-generated from the ...` at its end was written by hand, and whatever `NOTES.md` does not have is lost when it is replaced. Name each such README, and ask the user whether to move its content into `NOTES.md` first. The diffs cannot be shown yet, because the script that generates the READMEs reads the CLI version from the new CI workflow; "Apply" shows them before anything is replaced.

Present the plan as a table (destination, action, summary of changes) and wait for the user's approval. Show the full diff for every updated file before writing it.

## 5. Apply

Write the approved files. Then check them:

- `jq empty` on every JSON file written.
- `actionlint` on the workflows, when it is installed.
- For existing Features, confirm that each `test/<id>/test.sh` exists and each `test/<id>/scenarios.json` has at least one scenario, since the CI workflow tests every Feature under `src/` and fails one without them. Confirm the same of `test/_global/scenarios.json` when it exists. List any that are missing or have no scenario, and offer the `feature-testing` skill.
- For existing Features, list each `test/<id>/negative-tests.md`, the format of the negative tests before they ran in CI. `test-feature.yaml` runs only the scripts in `test/<id>/negative/`, so the cases in such a file are no longer tested. Offer the `feature-testing` skill to turn each case into a script, and to remove the file afterwards.
- For existing Features, once the CI workflow is written, and any content to keep is in `NOTES.md`, run `bash "${CLAUDE_PLUGIN_ROOT}/skills/feature-authoring/scripts/generate-readmes.sh" --check`. On exit 1, show the user the diffs and the missing READMEs it prints, wait for approval, then run the script without `--check` and list the `README.md` files it creates or changes. They belong in the same commit or pull request as the CI workflow, whose `readme` job fails otherwise. On exit 2, report its message.
- Confirm that exactly one workflow has the line `# dev-container-feature-development: ci`. `test-feature.yaml` checks the Feature ID, the Feature's test files, and its `architectures.json` when it runs.
- When the directory of an existing Feature has a name that `test-feature.yaml` rejects as an ID, anything other than lowercase letters and digits in groups separated by a single `.`, `_`, or `-`, point it out and suggest renaming the Feature.

## 6. Hand over the manual steps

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
3. **Renovate** (only when Renovate was chosen): install the [Renovate GitHub App](https://github.com/apps/renovate) for the repository. Renovate opens pull requests for vulnerable dependencies from Dependabot alerts, so in Settings → Advanced Security enable Dependabot alerts and disable Dependabot security updates; otherwise both open a pull request for the same fix.
4. **Codespaces**: when creating a Codespace, approve the requested Actions write permission, which `gh workflow run` needs.
5. **After the first release**: ghcr.io creates packages private. Make each one public at `https://github.com/<users|orgs>/<owner>/packages/container/<repo>%2F<id>/settings`. The `release` skill reminds about this too.

Finally, suggest committing the changes on a topic branch and opening a pull request, and offer the `new-feature` skill when `src/` is empty.
