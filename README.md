# agent-plugins

A [Claude Code plugin marketplace](https://code.claude.com/docs/en/plugin-marketplaces) by aetos382.

## Plugins

| Plugin | Description |
|---|---|
| [dev-container-feature-development](plugins/dev-container-feature-development) | Skills for authoring, testing, and releasing [Dev Container Features](https://containers.dev/implementors/features/). |
| [dotnet-repo](plugins/dotnet-repo) | Sets up the configuration files of a .NET repository, keeps them in line with shared conventions, and adds projects from templates. |
| [roslyn-analyzer](plugins/roslyn-analyzer) | Skills for developing Roslyn analyzers, code fixes, source generators, and diagnostic suppressors. |

See each plugin's README for its components and requirements.

## Installation

Add this marketplace, then install the plugins you need:

```
/plugin marketplace add aetos382/agent-plugins
/plugin install <plugin>@aetos382
```

The plugins target the latest version of Claude Code.

## License

[MIT](LICENSE)
