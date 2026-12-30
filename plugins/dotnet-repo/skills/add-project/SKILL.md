---
name: add-project
description: This skill should be used when the user asks to "add an analyzer project", "create a Roslyn analyzer project", "add a source generator project", "create the projects of this analyzer repository", "scaffold an analyzer and its tests", or runs /dotnet-repo:add-project. Creates a Roslyn analyzer or source generator project and its MSTest project from bundled templates, instead of dotnet new, in a .NET repository that /dotnet-repo:setup has set up, and adds them to the solution. Not for other kinds of projects, and not for adding diagnostics to an existing project.
argument-hint: <project name and what the analyzer does>
---

# Add projects to a .NET repository

Create an analyzer project and its test project from the templates in `assets/`, and add them to the solution. A source generator uses the same templates.

Never create a project with `dotnet new`: nearly everything it writes would have to be changed to fit Aetos.Build.Sdk. When the user wants a kind of project that has no template here, say so and stop.

Reply to the user in the language they use. This skill writes files in the working tree only. It never commits or pushes.

## 1. Survey

1. Determine the target repository: the one the user names, otherwise the one that contains the working directory. Run every command of this skill in its root (`git rev-parse --show-toplevel`). When the root ignores directories that hold other Git repositories and the user did not name the target, stop and ask which repository is meant.
2. Run `git status --short`. When a file that section 3 updates has uncommitted changes, ask the user to commit or stash them first. Right after `/dotnet-repo:setup` in a new repository, its files are still uncommitted; that is fine, go on.
3. Check that the repository is set up. When one of these is missing, stop and tell the user to run `/dotnet-repo:setup` first:
   - `Directory.Build.props` with `<Sdk Name="Aetos.Build.Sdk" />`
   - `Directory.Packages.props`
   - `global.json` with `Aetos.Build.Sdk` and `MSTest.Sdk` under `msbuild-sdks`
4. The version of `Aetos.Build.Sdk` in `global.json` must be **0.4.0 or later, below 0.5.0**. Earlier versions do not put the analyzer into the package. For an older version, tell the user to update the SDK first; for a newer one, to update this plugin first. Stop in both cases.
5. Find the solution in the root (`*.slnx`, `*.sln`). When there are several, ask which one to use.

## 2. Resolve template values

Take the project name and the description from the request, and ask for what is missing. The project name is also the package ID, the assembly name, and the root namespace, so it has to be a valid C# namespace.

| Placeholder | Value |
|---|---|
| `__PROJECT__` | The project name, such as `Aetos.MetaAnalyzers` |
| `__DESCRIPTION__` | One sentence in American English that says what the package does, escaped for XML. It becomes the description on nuget.org. |
| `__TEST_TARGET_FRAMEWORK__` | `net<major>.<minor>` of the .NET SDK that `dotnet --version` prints in the root |

`Directory.Packages.props` needs a `PackageVersion` for each package below. Leave the ones it already has as they are; Renovate updates them. Look up the versions of the others with `dotnet package search <id> --exact-match --source https://api.nuget.org/v3/index.json --format json`, and ignore prerelease versions.

| Package | Version |
|---|---|
| `Aetos.CSharpPolyfills`, `Aetos.ResxSourceGenerator` | The highest |
| `Microsoft.CodeAnalysis.CSharp` | The highest whose `<major>.<minor>` is not above the compiler of the .NET SDK in use |

A compiler does not load an analyzer that references a newer `Microsoft.CodeAnalysis.CSharp` than itself (`CS9057`). To get the version of the compiler: `dotnet --list-sdks` gives the directory of the version that `dotnet --version` prints, and `dotnet <directory>/<version>/Roslyn/bincore/csc.dll -version` prints the version of the compiler. Only its first two numbers count: with `5.12.0-1.26569.104`, `5.12.0` is allowed and `5.13.0` is not.

## 3. Plan

| Source | Destination |
|---|---|
| `assets/analyzer/analyzer.csproj.txt` | `Sources/__PROJECT__/__PROJECT__.csproj` |
| `assets/analyzer-tests/analyzer-tests.csproj.txt` | `Tests/__PROJECT__.Tests/__PROJECT__.Tests.csproj` |
| `assets/analyzer-tests/PlaceholderTests.cs` | `Tests/__PROJECT__.Tests/PlaceholderTests.cs` |
| The versions of section 2 | `Directory.Packages.props`, sorted by package ID |
| `<Solution />` | `<repository name>.slnx`, when there is no solution |
| A heading with the repository name, and the description | `README.md`, when there is none. The SDK puts it into the package, so it is in American English. |
| `"roslyn-analyzer@aetos382": true` | `enabledPlugins` in `.claude/settings.json`, when that file exists and does not mention the plugin. It has the skill that adds diagnostics. |

When a destination project already exists, stop and tell the user; this skill does not change existing projects.

Present the destinations, the resolved values, and the package versions, and point out that users of the package need a compiler at least as new as the chosen `Microsoft.CodeAnalysis.CSharp`. Wait for the user's approval before writing.

## 4. Apply

1. Write the approved files, without a byte order mark and with LF line endings. Search them for a leftover `__[A-Z_]+__`.
2. Add the projects to the solution, one at a time and with the folder named, first `dotnet sln <solution> add <analyzer project> --solution-folder Sources`, then `dotnet sln <solution> add <test project> --solution-folder Tests`. Without the option, adding the test project fails, because the command also tries to add the analyzer project that it references.
3. Run `dotnet build`. It also creates `packages.lock.json` for both projects, which belong in the commit.
4. Run `dotnet test`. The placeholder test passes.
5. Run `dotnet pack <analyzer project> --output <temporary directory>` and check with `unzip -l` or a similar tool that the package has `analyzers/dotnet/cs/__PROJECT__.dll`. Delete the temporary directory afterward.

Report every error and warning; do not suppress them. When the restore fails because a lock file is out of date, run `dotnet restore --force-evaluate` instead of editing the lock file.

## 5. Hand over

Tell the user what was created, and that:

- `PlaceholderTests.cs` is there only because CI fails without any test, and is to be deleted once there is a real one.
- `/roslyn-analyzer:add-diagnostic` adds the first diagnostic. When this run enabled that plugin, `pwsh .claude/install-plugins.ps1` installs it. The skill needs a repository without uncommitted changes, so the new files have to be committed first.

Finally, suggest committing the changes on a topic branch and opening a pull request.
