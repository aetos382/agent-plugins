# roslyn-analyzer

Claude Code plugin with skills for developing Roslyn analyzers, code fixes, source generators, and diagnostic suppressors.

## Skills

| Skill | Invocation | Purpose |
|-------|------------|---------|
| `add-diagnostic` | `/roslyn-analyzer:add-diagnostic <what the diagnostic should report>` or a natural-language request such as "add a diagnostic that warns when a Task is not awaited" | Adds the ID constant, DiagnosticDescriptor (or SuppressionDescriptor), resx strings, `AnalyzerReleases.Unshipped.md` row, and rule documentation, in a solution with the [layout](#layout) the skill sets up. |

The skill does not implement analysis logic, code fixes, or tests; it prepares everything around them.

## Layout

The skill is for a solution that starts out empty and gets all its diagnostics from this skill.
It does not adapt to a solution that is laid out differently: it stops and says what does not fit.
Some deviations, such as a missing package, show only when the project is built, after the edits: the skill then undoes its edits before it stops.
So that it can tell its edits from yours, it does not start while the repository has uncommitted changes.
Commit each diagnostic before you add the next one.
Do not stash it instead: the skill would not see its ID and would give the same one to the next diagnostic.
[`layout.md`](skills/add-diagnostic/references/layout.md) has the full rules; in short:

- The solution has one `DiagnosticIds.cs`, one `SuppressionIds.cs`, one `DiagnosticCategories.cs` and, if needed, one `DiagnosticCustomTags.cs`, all in the same directory, and one ID prefix.
- A solution can have several analyzer projects.
  Making the files above visible to each of them is up to you.
- A project has its strings in `Resources.resx`, and every string of a diagnostic is in it.
  They are in American English, and the project sets `NeutralLanguage` to `en-US`; other languages go to culture files such as `Resources.ja.resx`.

## Requirements

- The latest version of [Claude Code](https://claude.com/claude-code).
- The .NET SDK, version 10.0.300 or later.
  The skill's helpers are a file-based C# app, `tools/helper.cs`, which ships with the plugin and which the skill runs with `dotnet`.
  The first run restores a few packages from NuGet and compiles it; later runs reuse the result.
  It runs from a temporary directory and takes repository paths as arguments, so a `global.json` at your repository root, which `dotnet` applies to every folder beneath it, cannot pin it to an SDK that is not installed.
- In the project that reports the diagnostics, package references to `Microsoft.CodeAnalysis.CSharp` and [`Microsoft.CodeAnalysis.ResxSourceGenerator`](https://www.nuget.org/packages/Microsoft.CodeAnalysis.ResxSourceGenerator), which generates the resource class.
  The latter has prerelease versions only.
- In that project, the build settings of the MSBuild SDK [Aetos.Build.Sdk](https://github.com/aetos382/msbuild-sdks/blob/main/Sources/Aetos.Build.Sdk/README.md), which the code that the skill writes follows.
  Without them, the build can fail, since `LangVersion` has to be `latest`.
- `git` (used to check for uncommitted changes, to undo the edits of a failed run, and to derive the documentation URL from the `origin` remote).

## Installation

```
/plugin marketplace add aetos382/agent-plugins
/plugin install roslyn-analyzer@aetos382
```

## What the skill writes

- **ID**: PascalCase normative name (`TaskShouldBeAwaited`) with a value of the prefix plus a number (`CTS2001`).
  The leading one or two digits are the category number, so related rules stay adjacent.
  Suppressions have an `S` after the prefix and a sequence of their own (`CTSS0001`).
- **Descriptor**: defined in the analyzer / generator / suppressor class, or in `DiagnosticDescriptors.cs` when the project has that file, with the same name as the ID.
  That of a diagnostic has a `helpLinkUri` pointing at the rule's documentation page.
- **Resources**: `{Name}Title`, `{Name}Message`, `{Name}Description` (or `{Name}Justification`), added to every culture file in ID order.
- **Release tracking**: a row in `AnalyzerReleases.Unshipped.md` with a short description in the Notes column (suppressions are not tracked).
- **Documentation**: `docs/rules/<ID>.md` plus an index `README.md`, with the GitHub blob URL as the help link.
  Every diagnostic has a page, so adding one needs an `origin` remote on github.com.
