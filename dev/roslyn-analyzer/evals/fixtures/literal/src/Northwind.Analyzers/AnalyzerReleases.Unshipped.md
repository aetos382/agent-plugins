; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
NWD1001 | Usage    | Warning  | A disposable field should be disposed by its owner.
NWD1002 | Usage    | Warning  | A CancellationToken parameter should be forwarded to the calls the method makes.
