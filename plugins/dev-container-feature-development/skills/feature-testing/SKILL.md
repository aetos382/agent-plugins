---
name: feature-testing
description: This skill should be used when the user asks to "write a test for a feature", "add a scenario", "edit scenarios.json", "write test.sh", "add a negative test", "write duplicate.sh", "add an idempotency test", "change the architectures a feature is tested on", "add or drop a base image the repository tests on", "add an architecture to the repository", "change the runner of an architecture", or otherwise works on files under `test/<feature>/` in a Dev Container Features repository. Explains how `devcontainer features test` discovers and runs tests and how to cover failure paths it cannot express.
---

# Testing Dev Container Features

Tests live in `test/<id>/`, mirroring `src/<id>/`. They run with `devcontainer features test`, which builds a container with the Feature installed and then executes an assertion script inside it. A test passes when the build succeeds **and** the script exits 0. To run the tests, use the `run-feature-tests` skill; this skill covers writing them.

## Test kinds

| File | Kind | What the CLI does |
|---|---|---|
| `test/<id>/test.sh` | Auto-generated | Builds `--base-image` (default `ubuntu:focal`) with the Feature at default options, runs `test.sh`. CI runs this for every supported base image. |
| `test/<id>/scenarios.json` + `test/<id>/<name>.sh` | Scenario | Each top-level key is a scenario name whose value is a `devcontainer.json`. Builds it, runs `<name>.sh`. |
| `test/<id>/<name>/` | Scenario files | Copied into the scenario's `.devcontainer/`, e.g. a `Dockerfile` referenced by `"build": { "dockerfile": "Dockerfile" }`. Do not name a scenario `negative`, which would take the negative tests as its files. |
| `test/<id>/duplicate.sh` | Duplicate | Installs the Feature twice, first with option values the CLI picks and then with the defaults; the values are exposed as `<OPTION>` and `<OPTION>__DEFAULT`. |
| `test/_global/scenarios.json` | Global scenario | Scenarios spanning several Features. |
| `test/<id>/negative/<case>.sh` | Negative | Not read by the CLI. Cases it cannot express: failures, and second runs that the duplicate test cannot exercise. Each script starts its own containers. See "Negative tests" below. |
| `test/<id>/architectures.json` | Architectures | Not read by the CLI. Lists the architectures CI tests the Feature on; see "Architectures and CI" below. |

`test.sh` and a `scenarios.json` with at least one scenario are mandatory for every Feature, and `test/_global/scenarios.json`, when it exists, needs at least one scenario too. CI fails without them: the CLI itself fails the auto-generated run without `test.sh`, but passes when no scenario runs. Every Feature also needs an `architectures.json`, which names the architectures to test on (see "Architectures and CI" below); the global scenarios need one too.

Make every test script executable, following the rule in the `new-feature` skill: `chmod +x`, then record the mode with `git add --chmod=+x <files>`, since Git does not pick up the bit on Windows or with `core.fileMode=false`. Tell the user that this stages the files.

## What to cover

1. **Default options** (`test.sh`): the tool is on `PATH`, runs, is at the documented path with the documented owner and mode, and nothing is left behind that the Feature promises to clean up.
2. **Each option** (scenarios): one scenario per non-default value that changes behavior. Assert the effect of the option, not only that the build succeeded.
3. **Non-root remote user** (scenario): use one of the `mcr.microsoft.com/devcontainers/base` images of the repository's `base-images` (see below) with `"remoteUser": "vscode"` whenever the Feature touches the remote user's home, a file the remote user owns, or `PATH`. The check runs as that account. When the list has no such image, the repository departs from the principles in `${CLAUDE_PLUGIN_ROOT}/skills/feature-authoring/references/supported-platforms.md`, which ask for at least one: tell the user so, and that the non-root path is untested until one is added. Do not use an image outside the list instead. Where this item would be the only scenario, write one on an image of the list with `"remoteUser": "root"` and the default options instead, so that the Feature still has a scenario.
4. **Bare image** (scenario, when the Feature installs dependencies): an official Debian or Ubuntu image of `base-images` with `"remoteUser": "root"`, where tools like `curl` are missing, to exercise dependency installation. When the list has no such image, skip this item: dependency installation then runs on none of the supported images, so there is nothing for CI to test.

   When none of items 2, 3, 4, and 7 applies, write the non-root scenario of item 3 anyway, with the default options: it checks that the remote user can run what the Feature installed, which `test.sh` does not, since it runs as root. Every Feature needs at least one scenario (see above).
5. **Second runs** (`duplicate.sh`): when the Feature has options that change what is installed or configured. Assert what `NOTES.md` says a second run yields. The duplicate test installs with the non-default values first and with the defaults last, so where the later run wins, expect the result of `<OPTION>__DEFAULT`; where results add up, expect both. The duplicate test cannot exercise every Feature. Leave `duplicate.sh` out, and cover the second run with a negative test that runs `install.sh` twice, in these two situations:
   - The values the CLI picks fail on some base image, which fails the build. A Feature for one distribution refuses them on the others; so does any option whose valid values depend on the base image, such as a mirror URL.
   - The runs that matter are two runs with values set. The CLI never does that: its last run always uses the defaults, and for options without `enum` or `proposals` its first run does too. A Feature whose defaults do nothing is the usual case.
6. **Failure paths** (negative tests): invalid option values, verification failures, a missing dependency on an image without `apt-get`, and, for a Feature for one distribution, the refusal on the others.
7. **No-op paths** (scenario): when the Feature warns and changes nothing on a supported architecture, a scenario that turns the option on, on an image of a distribution the Feature is for. `test.sh` cannot cover this, because it runs with the default options, which do nothing anyway. The scenario runs on every architecture in `architectures.json`, so its script branches on `uname -m`: where the Feature works, assert the effect; where it does not, assert that nothing changed.

Scenarios pin their own `image`, so they run once per architecture rather than once per base image. Use only images of `base-images`, the repository's list of supported base images, written as they are there (including any digest), both for `image` and for the `FROM` of a scenario's Dockerfile. It is in the `with` of the `features` job of the CI workflow; "Where a repository's platforms are defined" in `${CLAUDE_PLUGIN_ROOT}/skills/feature-authoring/references/supported-platforms.md` says what to do when the repository has no CI workflow, and when to stop because the list cannot be read from it. Spread scenarios across its releases instead of putting all of them on one image. A scenario on any other image suggests support for a release that CI does not otherwise test, and it fails unrelated pull requests once that image stops being updated or is removed. The reusable workflow fails the Feature when a scenario uses an image that is not in the list, sets the image of a `FROM` with an `ARG`, or names no image at all. Images in the examples of this skill are illustrations, not kept up to date with new releases; take the ones to use from the repository's list.

To add or remove a base image or an architecture of the repository, or to change a runner, follow "Changing a repository's lists" in `supported-platforms.md`, which says what else changes with each.

## Architectures and CI

The CLI does not decide where tests run; the CI workflow does. The CI workflow is the workflow under `.github/workflows/` with a job whose `uses` is `aetos382/actions/.github/workflows/dev-container-features.yaml@<ref>`, usually `ci.yaml`; find it by that `uses`, not by its file name. It belongs to this plugin, and the `init-repository` skill replaces it with its template: do not edit it, except for the lines of `base-images` and `runners` when the repository's lists change, as "Changing a repository's lists" in `${CLAUDE_PLUGIN_ROOT}/skills/feature-authoring/references/supported-platforms.md` describes. It lists every Feature under `src/`, and `_global` when `test/_global/scenarios.json` exists, and tests each of them through that reusable workflow, so adding, removing, or renaming a Feature needs no change to it. When no workflow has that `uses`, suggest the `init-repository` skill, which creates the CI workflow. When the user declines, work on the files under `test/` only and do not edit any workflow, even one that tests the other Features: this plugin edits no workflow but the one it manages. Tell the user that CI does not test the Feature until `init-repository` has run.

CI runs the Feature's auto-generated and duplicate tests once per architecture and base image, and its scenarios once per architecture, each on a native runner of that architecture. It runs the negative tests once per architecture, on the same runners.

Each Feature lists the architectures to test it on in `test/<id>/architectures.json`, a JSON array of architectures of `runners` in the CI workflow:

```json
["amd64", "arm64"]
```

The architectures of `runners` are the ones the repository supports. List every one of them unless the upstream publishes no build for one (see the `feature-authoring` skill). The file is required and there is no default, so that the architectures a Feature is tested on are always stated rather than implied. The workflow fails when the file is missing or is not strict JSON, and on an empty list, a duplicate, or a name that is not in `runners`. The CLI does not read the file.

When `test/_global/scenarios.json` exists, `test/_global/architectures.json` does the same for the global scenarios. List only the architectures that every Feature used by the global scenarios supports.

- **Adding a Feature**: write its `architectures.json` along with its other test files.
- **Removing a Feature**: remove `test/<id>/` along with `src/<id>/`, and check whether the global scenarios used it.
- **Renaming a Feature**: move `test/<id>/` along with `src/<id>/`, and update the global scenarios that use it.
- **Changing the architectures of a Feature**: change the `uname -m` branches of `install.sh` and the Limitations of `NOTES.md` together with `architectures.json`, following the `feature-authoring` skill, since all three must agree. Leave out an architecture only when the upstream publishes no build for it. When the global scenarios use the Feature, narrow or extend `test/_global/architectures.json` so that it lists the architectures that every Feature used by the global scenarios supports. A negative test that applies only to an architecture you remove would then exit 77 on every architecture left and never run: rewrite it for one that stays, or remove it when the path it covers cannot be reached there, and ask the user which. A negative test that branches on the architecture of the Docker host because its expected output names it, as `unpublished_version.sh` does, would exit 77 on an architecture you add, and the case would not be tested there: add the architecture to its branches. A test that exits 77 because its method works on one architecture only, such as one that uses `linux32`, stays as it is. Then run the `feature-reviewer` agent on the Feature, which checks that `install.sh`, `NOTES.md`, and `architectures.json` agree and that the negative tests exit 77 only where the case does not apply.

## Writing assertion scripts

```bash
#!/bin/bash
# Ensures that <what this scenario guarantees, in one or two sentences>.
set -e

# shellcheck source=/dev/null
source 'dev-container-features-test-lib'

check 'mytool is on PATH' bash -c 'command -v mytool'
check 'mytool runs' mytool --version

reportResults
```

- Begin every script with a comment stating what the test guarantees and why it matters, not a restatement of the checks.
- `dev-container-features-test-lib` is injected by the CLI. Keep the `# shellcheck source=/dev/null` directive on the `source` line itself.
- `check <label> <command> [args...]` runs the command and records a failure when it exits non-zero. `reportResults` exits 1 when any check failed. Always call it last.
- With `set -e`, the first failing `check` ends the script. Keep `set -e` so that unexpected errors in setup code still fail the test.
- When a check needs shell syntax (pipes, `$(...)`, `&&`), wrap it in `bash -c '...'` with **single quotes**, so that expansion happens inside the container at check time. Add `# shellcheck disable=SC2016` once at the top of the file with a comment explaining why.
- Inside `bash -c` pipelines, add `set -o pipefail;` so that a failure on the left side is not masked.
- A negated check such as `! grep -q foo file` also passes when `grep` fails for another reason, such as a missing `file`. Guard every precondition the negation would otherwise hide: `[ -f file ] && ! grep -q foo file`, or `command -v dpkg >/dev/null && ! dpkg -S /usr/local/bin/mytool`.
- Test scripts run as the scenario's remote user. Checks that only make sense as root must be conditional on `id -u`.
- Scenario names become file names: use `snake_case` and make them describe the configuration (`pinned_version`, `non_root_user`).

Complete examples are in `examples/`.

## scenarios.json

```json
{
  "pinned_version": {
    "image": "ubuntu:24.04",
    "remoteUser": "root",
    "features": {
      "mytool": { "version": "1.2.3" }
    }
  }
}
```

- Reference the Feature under test by its bare ID (`"mytool"`), not by a registry path. Every scenario of `test/<id>/scenarios.json` lists the Feature under test under `features`; a scenario without it passes without installing the Feature.
- Write strict JSON, without comments or trailing commas. The CLI accepts both, but CI checks the file with `jq` and fails on them.
- Other Features from the same repository can be referenced by bare ID too; published Features by full reference.
- Pin image tags to a release (`debian:13`, not `debian:latest`) so that a new release does not break unrelated pull requests.

## Negative tests

The CLI treats a failed build as a failed test, so a case that is supposed to fail cannot be a scenario. Neither can a second run that the duplicate test cannot exercise (see "What to cover"); its case runs `install.sh` twice and expects exit status 0 from the second run, with the warning or the result that `NOTES.md` describes. Write each such case as a Bash script in `test/<id>/negative/`, named after the case in `snake_case` (`invalid_version.sh`). CI runs every script there on each architecture in `architectures.json`, on a native runner of that architecture, and a failing case fails CI like any other test. The `run-feature-tests` skill runs them locally too.

A script runs with `bash`, from the repository root, on the machine that runs the `docker` CLI: the CI runner, or the user's machine. It does not run inside a container; it starts the containers it needs. It exits 0 when the case passes, 77 when the case does not apply to the architecture of the Docker host, and with any other status when the case fails.

Write each script as in `examples/negative/`:

- A header comment naming the condition, what `install.sh` is expected to do, and which logic of `install.sh` the case covers.
- `set -euo pipefail`, so that a failing `docker` command fails the case. Record the exit status of `install.sh` with `|| status=$?`, so that the expected failure does not end the script.
- A fresh container for the case, `docker run -d --label dev-container-feature-development.negative-test=<id>/<case> -v "${PWD}/src/<id>:/mnt/f:ro" <image> sleep infinity`, removed by an `EXIT` trap, also after a failure. Set the trap, and create any temporary file, before starting the container, so that nothing is left behind whichever step fails. The label lets the `run-feature-tests` skill find a container that a killed script left behind without touching the user's other containers; give every container the script starts this label. Every case starts from its own container, so a case may modify it (for example disable `apt-get`) without affecting the next one. Take the image from `base-images`, written as it is there, as for scenarios. A case that needs other `docker run` flags (such as `--platform` or `--network none`), more containers, or more setup writes them in the script.
- `install.sh` run with `docker exec`, options passed as `-e <OPTION>=<value>`, and stderr captured in a file and printed to the log, so that a failure can be read from it.
- For a second run, the first run without `|| status=$?` and without capturing its stderr, so that `set -e` fails the case when the first run fails and its messages stay in the log; otherwise the second run starts from a broken state and its checks may still pass. Record and check the exit status of the second run as above.
- Checks of the exit status, exactly; of each expected stderr line, with `grep -qF`, which also accepts other lines in between (apt output, curl's own messages) and a line that continues past the expected text; and of the side effects, with further `docker exec` commands, such as that `/usr/local/bin/mytool` does not exist. A check that the image lacks something it can already have, such as a dependency like curl, fails whatever `install.sh` does on an image that already has it, and so does a case that needs such a lack, such as one that relies on `install.sh` having a package to install. Check the lack first, with a message that says so. A file that only the Feature installs, such as `/usr/local/bin/mytool`, needs no such check. Each failed check prints what it expected and exits 1.

Read the architecture of the Docker host with `docker info --format '{{.Architecture}}'`, which reports it as `uname -m` does, rather than with `uname -m` in the script, which reports the machine the script runs on. Assign it to a variable first, and fail when it is empty: inside `case` or `[`, a failing `docker info` does not stop the script under `set -e`, and its empty output would make the case exit 77 instead of failing. When the expected output depends on the architecture, such as a message that names it, branch on it, so that the case runs on every architecture. When the method works on one architecture only, print why the case does not apply and exit 77. For example, running `install.sh` under `linux32`, which makes `uname -m` report `i686`, exercises an unsupported-architecture path without emulating another CPU, but only on an x86_64 host. Exit 77 for nothing else, and make sure that at least one architecture in `architectures.json` runs each case: a case that exits 77 everywhere is never tested.

Keep each script self-contained, without helpers shared between scripts, so that it can be read on its own. It also runs on the user's machine, which may be a Mac with Bash 3.2: avoid `mapfile`, associative arrays, and GNU-specific flags such as `sed -i`. Make it executable like the other test scripts.

Whenever install.sh contains a failure path that `devcontainer features test` cannot cover, add a comment near it naming the negative test in `test/<id>/negative/` that covers it.

## Additional resources

- **`references/test-cli.md`** — `devcontainer features test` flags, how scenario directories are assembled, `checkMultiple`, duplicate-test variables, and debugging a failed build.
- **`examples/test.sh`** — default-options test.
- **`examples/scenarios.json`** and **`examples/non_root_user.sh`** — a scenario with a non-root remote user.
- **`examples/duplicate.sh`** — idempotency test.
- **`examples/negative/`** — negative tests: an invalid option value, a failed download whose message names the architecture, an unsupported architecture that only an x86_64 host can exercise, and a missing `apt-get`.
