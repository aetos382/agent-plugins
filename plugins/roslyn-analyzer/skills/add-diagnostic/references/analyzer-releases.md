# AnalyzerReleases.Shipped.md / AnalyzerReleases.Unshipped.md

`Microsoft.CodeAnalysis.Analyzers` ships a release-tracking analyzer (rules RS2000–RS2008).
It reads two additional files next to the analyzer project and reports RS2000 for every `DiagnosticDescriptor` whose ID is not listed in either.
`Microsoft.CodeAnalysis.Analyzers.targets`, which the package imports, adds both files as `AdditionalFiles` on its own when they exist in the project directory, so no csproj change is normally needed.

## Files

| File | Purpose | Edited by |
|------|---------|-----------|
| `AnalyzerReleases.Unshipped.md` | Rules added, changed, or removed since the last release | This skill (append new rules) |
| `AnalyzerReleases.Shipped.md` | History of every released version | Release process only (moves Unshipped content under a `## Release x.y` heading) |

One pair per project that has diagnostics, in the project directory.

## Format

```markdown
; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
CTS2002 | Usage | Warning | Forward the CancellationToken parameter to awaited calls that accept one
```

- Lines starting with `;` are comments.
- Section headings are exactly `### New Rules`, `### Removed Rules`, `### Changed Rules`.
- The table header row and separator row are required; column order is fixed.
- `Rule ID` is the value (`CTS2002`), `Category` and `Severity` must match the descriptor's `category` string and `defaultSeverity` name (`Error`, `Warning`, `Info`, `Hidden`), except that a rule with `isEnabledByDefault: false` has `Disabled` as its `Severity`, whatever its `defaultSeverity`.
  A mismatch triggers RS2001.
- **Notes**: a short plain-language sentence describing what the rule enforces.
  Not the analyzer class name, not the title verbatim.
  Keep it on one line and avoid `|`.

`### Changed Rules` (for reference; not written by this skill):

```markdown
### Changed Rules

Rule ID | New Category | New Severity | Old Category | Old Severity | Notes
--------|--------------|--------------|--------------|--------------|-------
CTS1001 | Design | Warning | Design | Info | Promoted after stabilizing
```

## Adding a rule

1. Locate `AnalyzerReleases.Unshipped.md` in the target project, the one that owns the descriptor (`inspect` → `projects[].analyzerReleases`).
2. If the `### New Rules` section exists, append one row after the last row of its table, keeping rows sorted by Rule ID when the existing rows are sorted.
3. If the section is missing (file only has the comment header), add a blank line, the heading, a blank line, the two header rows, and the new row.
4. If the file is missing, create **both** files:
   - `AnalyzerReleases.Shipped.md` with only the two comment lines (`; Shipped analyzer releases` and the help URL).
   - `AnalyzerReleases.Unshipped.md` from `examples/AnalyzerReleases.Unshipped.md`, replacing the rows.
     Do not add `<AdditionalFiles>` items for them.
     `Microsoft.CodeAnalysis.Analyzers` contributes both items from its own targets, conditioned on the files existing in the project directory, so their absence from the project file means nothing; adding the items by hand duplicates what the package already contributes.
     A pair in a subdirectory is not picked up.

End the file with a single newline.

## Suppressions

`SuppressionDescriptor` instances are not tracked by the release-tracking analyzer.
Do not add suppression IDs to either file.

## Related rules

| Rule | Trigger | Fix |
|------|---------|-----|
| RS2000 | Descriptor ID missing from both files | Add the row to Unshipped. |
| RS2001 | Category or severity in the latest entry for the rule differs from the descriptor | Correct the row when it is in Unshipped. When it is in Shipped, leave it: revert a category, which never changes after shipping, and for a severity add a `### Changed Rules` row to Unshipped or revert the descriptor. |
| RS2002 | Rule listed in Unshipped but no analyzer supports it | Remove the row, or restore the ID if it was renamed by mistake. |
| RS2003 | Rule listed in Shipped but no analyzer supports it any more | Add a `### Removed Rules` row to Unshipped, or restore the ID. Never delete the row from Shipped: it is the record of a release. |
| RS2004 | Rule listed under `### Removed Rules` but an analyzer still supports it | Remove that row, or finish removing the rule. |
| RS2005 | Rule listed twice in the same release | Remove the duplicate. |
| RS2006 | Rule listed again, unchanged, in a later release | Remove the row from Unshipped. |
| RS2007 | Row or heading malformed, including a release heading in Unshipped | Fix what the message quotes: four columns for New Rules, the exact section heading, `## Release x.y` in Shipped only. |
| RS2008 | No release-tracking files found | Create the pair. |
