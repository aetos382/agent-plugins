# dotnet-repo

A Claude Code plugin that sets up the configuration files of a .NET repository, keeps them in line with shared conventions, and adds projects from templates.

> [!WARNING]
> This plugin is for the author's personal use. You are welcome to use it, but feature requests are not accepted, and compatibility is not maintained: anything in it, including the templates, can change at any time without a migration path. It is at a very early alpha stage and comes with no warranty; use it at your own risk.

## Skills

| Skill | What it does |
|---|---|
| `/dotnet-repo:setup` | Creates the files below in a new repository, or updates existing ones to the current templates. Shows the plan and the diffs, and writes only after you approve. Lists the GitHub settings to change by hand. |
| `/dotnet-repo:add-project` | Creates a Roslyn analyzer or source generator project and its MSTest project, and adds them to the solution. Shows the plan, and writes only after you approve. Then builds, tests, and packs them. |

They also run when you describe the task in your own words. Run `setup` again whenever its templates change; there is no separate update command. `add-project` only creates projects and never changes existing ones.

## Files that `setup` writes

| File | When it already exists |
|---|---|
| `.editorconfig`, `.gitattributes`, `.gitignore`, `NuGet.config`, `global.json`, `renovate.json` | Merged with the template. What only your repository has is kept. |
| `.github/workflows/ci.yml` | A workflow that already calls [`aetos382/actions/dotnet-test`](https://github.com/aetos382/actions) is merged with the template, whatever its name. When another workflow builds or tests the projects, no file is written. |
| `.github/dependabot.yml` | Merged with the template. |
| `.gitconfig`, `.githooks/block-commit-to-main.sh` | Merged with the template. Not written when the repository manages Git hooks in another way. |
| `.claude/settings.json`, `.claude/install-plugins.ps1` | Merged with the template. |
| `.devcontainer/` | Left as it is, except that missing steps to enable the hooks and the plugins are proposed. |
| `Directory.Build.props`, `Directory.Packages.props`, `LICENSE` | Left as it is. |

When it writes the workflow, the skill also has `gh actions-lock` create or update `.github/workflows/actions.lock`.

Build settings and analyzer rules are not among them. They come from the MSBuild SDK [Aetos.Build.Sdk](https://github.com/aetos382/msbuild-sdks/blob/main/Sources/Aetos.Build.Sdk/README.md), which Renovate updates through `global.json`.

## Requirements

- The latest version of [Claude Code](https://claude.com/claude-code).
- `git`, version 2.54 or later for the Git hooks to run.
- The .NET SDK, version 10 or later.
- `Aetos.Build.Sdk` 0.3.0 or later, below 0.5.0. In a repository that already has projects or a `Directory.Build.props`, adopt it before running the skill; in a new one, `setup` adds it. `add-project` needs 0.4.0 or later.
- The repository's dependencies are updated by [Renovate](https://github.com/apps/renovate) with the shared presets of [aetos382/renovate-presets](https://github.com/aetos382/renovate-presets).
- [GitHub CLI](https://cli.github.com/) (`gh`), signed in, with the [gh-actions-lock](https://github.com/github/gh-actions-lock) extension.

## Installation

The files that the skill writes enable this plugin in the repository. To run `setup` for the first time, install the plugin in user scope, which is the default:

```
/plugin marketplace add aetos382/agent-plugins
/plugin install dotnet-repo@aetos382
```
