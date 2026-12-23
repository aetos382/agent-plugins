# dotnet-repo

A Claude Code plugin that sets up the configuration files of a .NET repository and keeps them in line with shared conventions.

> [!WARNING]
> This plugin is for the author's personal use. You are welcome to use it, but feature requests are not accepted, and compatibility is not maintained: anything in it, including the templates, can change at any time without a migration path. It is at a very early alpha stage and comes with no warranty; use it at your own risk.

## Skill

| Skill | What it does |
|---|---|
| `/dotnet-repo:setup` | Creates the files below in a new repository, or updates existing ones to the current templates. Shows the plan and the diffs, and writes only after you approve. Lists the GitHub settings to change by hand. |

It also runs when you describe the task in your own words. Run it again whenever the templates change; there is no separate update command.

## Files

| File | When it already exists |
|---|---|
| `.editorconfig`, `.gitattributes`, `.gitignore`, `NuGet.config`, `global.json`, `renovate.json` | Merged with the template. What only your repository has is kept. |
| `.github/dependabot.yml` (only with a dev container) | Merged with the template. |
| `Directory.Build.props`, `Directory.Packages.props`, `LICENSE` | Left as it is. |

Build settings and analyzer rules are not among them. They come from the MSBuild SDK [Aetos.Build.Sdk](https://github.com/aetos382/msbuild-sdks/blob/main/Sources/Aetos.Build.Sdk/README.md), which Renovate updates through `global.json`.

## Requirements

- The latest version of [Claude Code](https://claude.com/claude-code).
- `git`.
- The .NET SDK, version 10 or later.
- `Aetos.Build.Sdk` 0.1.2 or later, below 0.2.0. In a repository that already has projects or a `Directory.Build.props`, adopt it before running the skill; in a new one, the skill adds it.
- The repository's dependencies are updated by [Renovate](https://github.com/apps/renovate) with the shared presets of [aetos382/renovate-presets](https://github.com/aetos382/renovate-presets).
- [GitHub CLI](https://cli.github.com/) (`gh`), only for a repository that has `.github/workflows/actions.lock`, to look up the version of gh-actions-lock.

## Installation

```
/plugin marketplace add aetos382/agent-plugins
/plugin install dotnet-repo@aetos382
```
