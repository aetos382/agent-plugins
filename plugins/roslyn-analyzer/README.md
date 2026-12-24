# roslyn-analyzer

Claude Code plugin with skills for developing Roslyn analyzers, code fixes, source generators, and diagnostic suppressors.

## Skills

| Skill | Invocation | Purpose |
|-------|------------|---------|
| `add-diagnostic` | `/roslyn-analyzer:add-diagnostic <what the diagnostic should report>` or a natural-language request such as "add a diagnostic that warns when a Task is not awaited" | Adds the ID constant, DiagnosticDescriptor (or SuppressionDescriptor), resx strings, `AnalyzerReleases.Unshipped.md` row, and optional rule documentation, following the repository's existing conventions. |

The skill does not implement analysis logic, code fixes, or tests; it prepares everything around them.

## Requirements

- The latest version of [Claude Code](https://claude.com/claude-code).
- The .NET SDK, version 10.0.300 or later.
  The skill's helpers are a file-based C# app, `tools/helper.cs`, which ships with the plugin and which the skill runs with `dotnet`.
  The first run restores a few packages from NuGet and compiles it; later runs reuse the result.
  It runs from a temporary directory and takes repository paths as arguments, so a `global.json` at your repository root, which `dotnet` applies to every folder beneath it, cannot pin it to an SDK that is not installed.
- `git` (used to derive the documentation URL from the `origin` remote).
- [GitHub CLI](https://cli.github.com/) (`gh`), optional, to look up the default branch when the local clone does not record it.

## Installation

```
/plugin marketplace add aetos382/agent-plugins
/plugin install roslyn-analyzer@aetos382
```

## Conventions the skill enforces

- **ID**: PascalCase normative name (`TaskShouldBeAwaited`) with a value of a three-letter prefix plus a zero-padded number (`CTS2001`).
  The leading digit is a category band, so related rules stay adjacent.
  IDs live in a dedicated `DiagnosticIds.cs`; suppressions in `SuppressionIds.cs` with values of the form `CTSS0001`.
- **Descriptor**: defined in the analyzer / generator / suppressor class, same name as the ID, with `helpLinkUri` pointing at the rule's documentation page when one exists.
- **Resources**: `{Name}Title`, `{Name}Message`, `{Name}Description` (or `{Name}Justification`), added to every culture file in ID order.
  Only `.resx` files are edited; when the project uses Visual Studio's `ResXFileCodeGenerator`, the skill reminds you to regenerate `Resources.Designer.cs`.
- **Release tracking**: a row in `AnalyzerReleases.Unshipped.md` with a short description in the Notes column (suppressions are not tracked).
- **Documentation**: `docs/rules/<ID>.md` plus an index `README.md`, with the GitHub blob URL as the help link.

## Configuration

Detection from the repository is usually enough.
To pin conventions, commit `.claude/roslyn-analyzer/add-diagnostic.md` (the directory is the plugin name, the file the skill name):

````markdown
Free-form notes for the skill go here.

```json
{
  "diagnosticPrefix": "CTS",
  "idDigits": 4,
  "diagnosticIdsFile": "src/Contoso.Analyzers/DiagnosticIds.cs",
  "suppressionIdsFile": "src/Contoso.Analyzers/SuppressionIds.cs",
  // Category name -> band (the leading digit of the number).
  "categories": { "Design": 1, "Usage": 2, "Performance": 3 },
  "docsDir": "docs/rules",
  "docsIndexFile": "README.md",
  "docUrlTemplate": "https://github.com/{owner}/{repo}/blob/{branch}/{path}",
  "idSharing": "AnalyzerProject",
}
```
````

The settings live in the first fenced `json` block, so the file stays an ordinary Markdown document that renders and highlights anywhere.
`//` comments and trailing commas are allowed.
A malformed block is reported with a line number rather than silently ignored, so a mistyped key cannot pass for a missing one, and so is a value that cannot mean what its key stands for.
Everything outside the block is free-form notes the skill reads and follows.

Every key is optional.
See [`skills/add-diagnostic/examples/add-diagnostic.md`](skills/add-diagnostic/examples/add-diagnostic.md) for the full list.
