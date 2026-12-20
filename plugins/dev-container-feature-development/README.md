# dev-container-feature-development

A Claude Code plugin for authoring, testing, and releasing [Dev Container Features](https://containers.dev/implementors/features/) in a repository laid out like [devcontainers/feature-starter](https://github.com/devcontainers/feature-starter) (`src/<id>/`, `test/<id>/`), published to ghcr.io with [devcontainers/action](https://github.com/devcontainers/action).

> [!WARNING]
> This plugin is for the author's personal use. You are welcome to use it, but feature requests are not accepted, and compatibility is not maintained: anything in it, including the templates and the layout it expects of a repository, can change at any time without a migration path. It is at a very early alpha stage and comes with no warranty; use it at your own risk.

## Components

### Skills you invoke

| Skill | What it does |
|---|---|
| `/dev-container-feature-development:init-repository` | Creates the CI and release workflows, the Renovate and Dependabot configuration, `actions.lock`, the dev container, README, and `.gitattributes` in a new repository, or updates them in a repository it set up, and lists the GitHub settings to change by hand. |
| `/dev-container-feature-development:new-feature [id] [what it installs]` | Researches the upstream, asks about the design, implements `install.sh` with its tests, runs them, and has the result reviewed. |
| `/dev-container-feature-development:run-feature-tests [id ...]` | Runs the tests on every supported base image and all scenarios, runs the negative tests, and analyzes failures. Uses CI results when Docker is unavailable. |
| `/dev-container-feature-development:release [id ...]` | Finds Features with unreleased changes, bumps versions through a pull request, runs the release workflow, and verifies the published tags. |

`new-feature`, `run-feature-tests`, and `init-repository` also run when you describe the task in your own words. `release` runs only when invoked explicitly.

### Skills loaded automatically

| Skill | When it applies |
|---|---|
| `feature-authoring` | Editing `src/<id>/`: the `devcontainer-feature.json` schema, `install.sh` conventions, where the repository defines its supported platforms, and dependency policy. |
| `feature-testing` | Editing `test/<id>/`: test kinds, scenarios, assertion scripts, and negative tests. |

### Agent

| Agent | What it does |
|---|---|
| `feature-reviewer` | Reviews a Feature and its tests against the authoring policy and reports numbered findings. Runs at the end of `new-feature`, when you ask for a review, and after the repository's base images or architectures change, across every Feature. |

## Conventions applied to Features

- Each repository decides the distributions and architectures it supports, as the `base-images` and `runners` that its CI workflow passes to the reusable workflow `aetos382/actions/.github/workflows/dev-container-features.yaml`. Features must work on every base image there, and CI tests them all. Only what CI tests counts as supported. The plugin's rules and templates cover Debian and Ubuntu on amd64 and arm64, tested on GitHub-hosted runners; a repository may go beyond them on its own.
- The base images are pinned to releases and include at least one `mcr.microsoft.com/devcontainers/base` image, which most dev containers are built on and which tests a non-root user. Each architecture is tested on a native runner of that architecture. The plugin has no lists of its own: for a new repository, `init-repository` checks the current releases, images, and runners upstream, proposes lists, and asks the user; [supported-platforms.md](skills/feature-authoring/references/supported-platforms.md) explains how they are chosen. `init-repository` never changes these lists in an existing repository.
- Each Feature lists its architectures in `test/<id>/architectures.json`, and may leave one out only when the upstream publishes no build for it.
- Missing dependencies are installed with `apt-get`. When a dependency is missing and `apt-get` is not available, the Feature fails with a message saying that a Debian- or Ubuntu-based image is needed.
- Downloads are verified by checksum or signature.
- Dependencies, tested distributions, and tested architectures are documented in each Feature's `NOTES.md`.
- Failure paths that `devcontainer features test` cannot express are tested by scripts in `test/<id>/negative/`, which CI runs on every architecture the Feature is tested on, as it runs the other tests.

## Requirements

- The latest version of [Claude Code](https://claude.com/claude-code).
- `git`.
- The repository must be hosted on GitHub, and Features are published to ghcr.io.
- The repository's dependencies are updated by [Renovate](https://github.com/apps/renovate) with the shared presets of [aetos382/renovate-presets](https://github.com/aetos382/renovate-presets), and the dev container's Features by Dependabot. Actions are pinned in `.github/workflows/actions.lock`, which `init-repository` writes with the gh extension [gh-actions-lock](https://github.com/github/gh-actions-lock) (`gh extension install github/gh-actions-lock`).
- The CI workflow calls the reusable workflow `dev-container-features.yaml` and the `ci-passed` action of [aetos382/actions](https://github.com/aetos382/actions), so GitHub Actions of the repository must be allowed to use them.
- [GitHub CLI](https://cli.github.com/) (`gh`), signed in to an account with access to the repository. `release` and `init-repository` require it; `run-feature-tests` needs it to read CI results, and `new-feature` uses it to research GitHub-hosted upstreams. Generating each Feature's `README.md` also requires it, to read the repository's name, so everything listed under `npx` below needs `gh` too.
- `curl` and `jq`, for `release` and `init-repository`, and for checking that a base image is published when one is added to a repository's list. `feature-reviewer` also uses `jq` to check JSON files when it is installed.
- `npx` and `npm` ([Node.js](https://nodejs.org/)), for generating each Feature's `README.md` with the devcontainer CLI version that the CI workflow pins, the one it also runs the tests with. `new-feature`, `release`, `init-repository`, and `feature-reviewer` run `npx`, and so does editing a Feature's `devcontainer-feature.json` or `NOTES.md`. `init-repository` uses `npm` to look up the latest CLI version, which it pins in the CI workflow.
- For running tests locally with `run-feature-tests`: Docker and the [Dev Container CLI](https://github.com/devcontainers/cli) (`npm install -g @devcontainers/cli`). Negative tests run on the host rather than in a container, and bind-mount the working directory, so the Docker daemon must be able to see it; with docker-outside-of-docker inside a dev container, they are reported as not run locally. Without Docker or the CLI, `run-feature-tests` reads the results of the CI workflow instead, negative tests included.
- Optional: `shellcheck`, used by `new-feature` and `feature-reviewer`, and `actionlint`, used by `init-repository`, when installed.

## Installation

```
/plugin marketplace add aetos382/agent-plugins
/plugin install dev-container-feature-development@aetos382
```

## Typical flow

1. `/dev-container-feature-development:init-repository` in a new repository, then apply the manual settings it lists.
2. `/dev-container-feature-development:new-feature` for each Feature.
3. Commit, open a pull request, and merge when CI passes.
4. `/dev-container-feature-development:release`.
