---
name: run-feature-tests
description: This skill should be used when the user asks to "test the feature", "run the feature tests", "run devcontainer features test", "check whether the feature works on Debian", "why is the feature test failing", or runs /dev-container-feature-development:run-feature-tests. Runs a Dev Container Feature's tests on every supported base image locally (or reads CI results when Docker is unavailable), runs the negative tests, and analyzes failures.
argument-hint: "[feature-id ...]"
allowed-tools: Bash(devcontainer features test *), Bash(docker info), Bash(docker info *), Bash(command -v *), Bash(git diff *), Bash(git status *), Bash(git merge-base *), Bash(git rev-parse *), Bash(git branch --show-current), Bash(gh repo view *), Bash(gh pr view *), Bash(gh run list *), Bash(gh run view *), Bash(gh run watch *)
---

# Run Dev Container Feature tests

Run the tests of one or more Features and report the results per Feature, base image, and scenario. Test authoring is covered by the `feature-testing` skill; consult it when a failure turns out to be a problem in a test.

Reply to the user in the language they use.

## Trust

Tests execute code from the repository: `install.sh` and scenario configurations run in containers that can request privileges or mounts, and negative tests are scripts that run on this machine itself. Run them only in a repository the user trusts. When the repository was cloned from a source the user has not mentioned owning or reviewing, say so and ask before running anything.

`bash`, `docker run`, `docker exec`, and `docker rm` are deliberately not pre-approved, so the user approves each negative test before it runs.

## 1. Determine the targets

- When arguments are given, treat each as a Feature ID and confirm that `src/<id>/devcontainer-feature.json` exists.
- Otherwise, take the Features whose `src/<id>/` or `test/<id>/` changed relative to the default branch:

  ```bash
  git diff --name-only "$(git merge-base HEAD origin/HEAD)" -- src test
  git status --porcelain -- src test
  ```

  When `origin/HEAD` is not set, find the default branch with `gh repo view --json defaultBranchRef --jq .defaultBranchRef.name` and use `origin/<branch>`.

  Include `test/_global` when anything under it changed. When nothing changed, ask whether to test all Features.

## 2. Choose where to run

When the repository has no CI workflow, the workflow under `.github/workflows/` with the line `# dev-container-feature-development: ci`, it has no list of supported platforms to run the tests on, and CI tests nothing. Run nothing, neither locally nor on CI: report every target as not run for that reason, and suggest the `init-repository` skill, which creates the CI workflow with lists the user chooses ("Where a repository's platforms are defined" in `${CLAUDE_PLUGIN_ROOT}/skills/feature-authoring/references/supported-platforms.md`). The rest of this skill assumes that the CI workflow exists.

Run locally when both `command -v devcontainer` and `docker info` succeed. Otherwise use CI (section 5) and tell the user why local execution was not possible (no Docker daemon, or no Dev Container CLI; the CLI installs with `npm install -g @devcontainers/cli`).

A local run covers only the architecture of the Docker host: `docker info --format '{{.Architecture}}'` reports it as `uname -m` does, and "Architecture names" in `${CLAUDE_PLUGIN_ROOT}/skills/feature-authoring/references/supported-platforms.md` maps that to an architecture name. When the table does not have the host's value, the host has no name. The supported architectures are the keys of `RUNNERS` in `.github/workflows/test-feature.yaml`, the reusable workflow that the CI workflow calls; "Where a repository's platforms are defined" in `supported-platforms.md` says when to stop because they cannot be read from that file. When the host's architecture has no name, or its name is not a supported architecture, no Feature can be tested locally on this host: use CI. Otherwise compare it with each target's `architectures.json` (`test/<id>/architectures.json`, or `test/_global/architectures.json` for `test/_global`), described in the `feature-testing` skill:

- A target whose file does not list the host architecture cannot be tested locally. Use CI for it.
- The listed architectures other than the host's are covered only by CI. After the local run, offer to check them with section 5, and until then report them as not run. Never report a Feature as tested on an architecture that only the local run covered, or on one that nothing ran.
- A target without `architectures.json` fails in CI until the file is added. Run such a target locally on the host architecture anyway, and report every other supported architecture as not run. Report the missing file and offer the `feature-testing` skill, which writes it.

## 3. Run locally

### Base images

Read the `baseImage` list from the matrix of `.github/workflows/test-feature.yaml`, the reusable workflow that the CI workflow calls, so that local runs match CI. The CI workflow is the workflow under `.github/workflows/` with the line `# dev-container-feature-development: ci`; do not read other workflows, even ones that run `devcontainer features test`. When the CI workflow exists but the list cannot be read from `test-feature.yaml`, stop as "Where a repository's platforms are defined" in `${CLAUDE_PLUGIN_ROOT}/skills/feature-authoring/references/supported-platforms.md` says. The list is the repository's set of supported base images; run with it as it is, including any digest.

### Commands

For each target Feature, run these from the repository root, one command per Bash call, sequentially. Builds take minutes: set the Bash timeout to the maximum, or run in the background and wait for completion.

```bash
# Auto-generated test (and duplicate.sh, if present), once per base image.
devcontainer features test -p . -f <id> --skip-scenarios -i <image>

# Scenarios, once.
devcontainer features test -p . -f <id> --skip-autogenerated --skip-duplicated
```

When `test/_global` is a target, also run `devcontainer features test -p . --global-scenarios-only`.

When a run fails, keep going with the remaining images and scenarios, so that the report shows whether the failure is specific to one image.

### Negative tests

Run every script in `test/<id>/negative/`, the negative tests that the `feature-testing` skill describes (section "Negative tests"). They run on this machine, not in a container, and start their own containers.

When `test/<id>/negative-tests.md` exists, it is the format of an earlier version of this plugin, which neither this skill nor CI runs. Report each of its cases as not run for that reason, and offer the `feature-testing` skill to turn them into scripts in `test/<id>/negative/`.

1. Confirm once that the Docker daemon can see the working directory, since every script mounts `src/<id>` from it: `docker run --rm -v "$PWD/src/<id>:/mnt/f:ro" <image> test -f /mnt/f/install.sh`, with the first image of the `baseImage` matrix. Tell the outcomes apart by the exit status:
   - 1: `test -f` found no `install.sh`, silently, so the Docker daemon cannot see the working directory (typical with docker-outside-of-docker in a dev container, where the daemon mounts an empty directory instead). Report every negative test as not run locally for that reason.
   - Any other status but 0: Docker itself failed, for example to pull the image (125) or to run `test` in it (126 or 127), and says why on stderr. Report every negative test as not run locally, with that output and the exit status, rather than as a working directory the daemon cannot see.

   In both cases, do not count the negative tests as failures, and point to their results in CI (section 5).
2. Run each script on its own, from the repository root: `bash test/<id>/negative/<case>.sh`. Run every script, also after one fails.
3. Read the result from the exit status: 0 is passed, 77 is not run because the case does not apply to the architecture of this Docker host (report the reason the script printed; such a case runs in CI on the architectures it applies to, so say so in the report, and offer to read its result there, as section 5 describes), and any other status is a failure, whose output says which check failed.

When a script fails or is interrupted, look for containers it left behind with `docker ps -a --filter label=dev-container-feature-development.negative-test`, which lists only the containers that negative tests start, and remove those with `docker rm -f`. Do not remove containers without that label, even ones from the same image: they may be the user's.

Never report a case that was not run as passed.

## 4. Analyze failures

For each failure, read the log from the first error rather than the last lines, and classify it:

| Class | Typical signs | Next step |
|---|---|---|
| `install.sh` bug | The Feature's own error message, a shell error, a wrong path | Point to the line and propose a fix |
| Test bug | Build succeeded, a `check` failed although the behavior is correct | Propose a fix to the test |
| Image difference | Fails on one base image only (missing package, different default) | Identify the difference and propose handling it in `install.sh` |
| Upstream or network | HTTP 5xx, 429, timeouts, TLS errors from a download | Rerun that case once; report as flaky when it then passes |
| Environment | Docker or CLI errors before `install.sh` runs | Report; not a Feature problem |

Rerun a single case with `--filter <scenario>` or `-i <image>`, adding `--log-level debug` or `--preserve-test-containers` when the log is not enough. The flags and debugging steps are in `${CLAUDE_PLUGIN_ROOT}/skills/feature-testing/references/test-cli.md`.

Present proposed fixes; apply them only when the user asks.

## 5. Use CI instead

1. Use the CI workflow, the workflow under `.github/workflows/` with the line `# dev-container-feature-development: ci` (usually `ci.yaml`), not the reusable workflow it calls: runs are recorded under the caller. Note its triggers. Do not use other workflows, even ones that run `devcontainer features test`.
2. The CI result must correspond to the local `HEAD`. When the current branch has no upstream or the local branch is ahead of it, ask the user whether to push; do not push without approval.
3. Make sure a run exists for `HEAD`. Workflows created by the `init-repository` skill run on pull requests and on `workflow_dispatch`, not on pushes to topic branches:
   - When `gh pr view --json number` finds a pull request for the branch, the push triggers a run.
   - Otherwise, offer the user two options and wait for a choice: open a draft pull request, or dispatch the workflow on the branch with `gh workflow run <file> --ref <branch>`.
4. Find the run:

   ```bash
   gh run list --workflow <file> --branch "$(git branch --show-current)" --limit 10 --json databaseId,headSha,event,status,conclusion,url
   ```

   Pick the run whose `headSha` equals `git rev-parse HEAD`. When none exists yet, wait a few seconds and retry; report after about a minute without a run.
5. Wait with `gh run watch <id> --exit-status`. On failure, read `gh run view <id> --log-failed` and analyze as in section 4. Read the results per architecture from the job names (`gh run view <id> --json jobs`). In the workflows created by `init-repository`, a job name starts with the job of the CI workflow that tests the target, `test (<id>)` or `test (_global)`, followed by the kind of test and its architecture, plus the base image for auto-generated tests: for example `test (mytool) / autogenerated (arm64, debian:13)`, `test (mytool) / scenarios (amd64)`, or `test (_global) / global (arm64)`. A failure on one architecture only is usually an upstream build or an image difference. When `test (<id>) / targets` fails, no test of that target ran, and its other jobs show as skipped: report its `##[error]` line, which names what to fix, rather than results per architecture. The workflow writes such lines as `::error::` commands, and the log shows them with `##[error]`; a line with `::error::` in the log is the source of the step, not a result. When the job `features` fails, no target was tested at all.
6. The negative tests run in the jobs `test (<id>) / negative (<arch>)`, one per architecture. Read the result of each case from the job's log (`gh run view <id> --job <job-id> --log`): a case that passed has a line `Passed: <script>`, a failed case has a line `##[error]<script> failed with exit status <n>.`, and a case that does not apply to the architecture has a line `##[notice]Not run on <arch>: <script> does not apply to this architecture.` instead. As in the `targets` job, the workflow writes the last two as `::error::` and `::notice::` commands, which the log shows in this form. For each script in `test/<id>/negative/`, look for one of these three lines in the log of each architecture; a script with none of them did not run on that architecture, for example because the step stopped before reaching it. A line `The Feature '<id>' has no negative tests.` means the job found no scripts. Report a case that ran on no architecture as not run. When `test/<id>/negative-tests.md` exists, report its cases as not run, as "Negative tests" in section 3 describes, whatever the log says.

## 6. Report

Summarize in a table: rows are Features × architecture × (each base image, each scenario, each negative case), and columns are where it ran (local or CI), result, and a one-line note. List failures with their classification and proposed fix below the table. Mention anything that was not run and why.
