# DiagnosticDescriptor and SuppressionDescriptor

## Where the descriptor lives

A `private static readonly` field in the class that reports it, named like the ID.
When the target project has a `DiagnosticDescriptors.cs` (`descriptorsFile` in the output of `inspect`), the field goes there instead, `internal`, and the reporting class refers to it.

```csharp
private static readonly DiagnosticDescriptor DisposableFieldShouldBeDisposed = new DiagnosticDescriptor(
    id: DiagnosticIds.DisposableFieldShouldBeDisposed,
    title: new LocalizableResourceString(nameof(Resources.DisposableFieldShouldBeDisposedTitle), Resources.ResourceManager, typeof(Resources)),
    messageFormat: new LocalizableResourceString(nameof(Resources.DisposableFieldShouldBeDisposedMessage), Resources.ResourceManager, typeof(Resources)),
    category: DiagnosticCategories.Design,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: new LocalizableResourceString(nameof(Resources.DisposableFieldShouldBeDisposedDescription), Resources.ResourceManager, typeof(Resources)),
    helpLinkUri: "https://github.com/contoso/analyzers/blob/main/docs/rules/CTS1001.md");
```

Use named arguments.

List the field in the `SupportedDiagnostics` of the reporting class; an analyzer that reports a descriptor not listed there throws.
A source generator has no such list.

Write `new DiagnosticDescriptor(...)` and `ImmutableArray.Create(...)` in new code, and shorten them only when the build asks for it (IDE0090, IDE0303): `new(...)` and collection expressions need a newer language version or `System.Collections.Immutable` than an analyzer project may have.

A new analyzer class has the `[DiagnosticAnalyzer(LanguageNames.CSharp)]` attribute, the descriptor, `SupportedDiagnostics`, and an `Initialize` that calls `EnableConcurrentExecution()` and `ConfigureGeneratedCodeAnalysis(...)` and nothing else.

## Descriptor fields

### title, messageFormat, description

All three are `LocalizableResourceString` instances for the resx entries `{Name}Title`, `{Name}Message` and `{Name}Description`.
Guidelines that keep `Microsoft.CodeAnalysis.Analyzers` quiet:

| Field | Guideline | Analyzer rule |
|-------|-----------|---------------|
| Title | Short noun phrase or normative sentence without a trailing period, no line breaks. Sentence case. Example: `Disposable field should be disposed` | RS1031 |
| Message | One sentence, no trailing period, no line breaks; a multi-sentence message may end with a period. Use `{0}`, `{1}` placeholders for arguments and quote symbol names as `'{0}'`. Example: `Field '{0}' is IDisposable but is never disposed` | RS1032 |
| Description | One or more full sentences ending with punctuation. Explains *why* and hints at the fix. Example: `Types that own IDisposable fields should dispose them in their own Dispose method.` | RS1033 |

Ask the user which arguments the message takes (symbol name, type name, member name, count).
Record the argument order in a comment above the descriptor when there are two or more arguments, because the `Diagnostic.Create` call sites must pass them in the same order.

### category

A constant from `DiagnosticCategories.cs` (`DiagnosticCategories.Design`).
Infer the category from the description when it is obvious (naming rule → Naming, allocation → Performance, misuse of an API → Usage, type shape → Design, security → Security, maintainability → Maintainability, reliability → Reliability).
Ask when unsure.
The category also picks the category number of the ID (see `references/id-conventions.md`).

### defaultSeverity

Always ask.
One answer is spelled three ways, so convert it consistently in the descriptor, in the AnalyzerReleases row, and wherever a default severity is written down:

| User says | `defaultSeverity` | AnalyzerReleases `Severity` | `.editorconfig` |
|-----------|-------------------|-----------------------------|-----------------|
| error | `DiagnosticSeverity.Error` | `Error` | `error` |
| warning | `DiagnosticSeverity.Warning` | `Warning` | `warning` |
| suggestion, info | `DiagnosticSeverity.Info` | `Info` | `suggestion` |
| hidden, silent | `DiagnosticSeverity.Hidden` | `Hidden` | `silent` |

Offer this guidance when the user wants a recommendation:

| Severity | Use for |
|----------|---------|
| `Error` | Code that will fail at runtime or violates a hard contract; the build must break. |
| `Warning` | Likely bugs and important guidelines; the default for most rules. |
| `Info` | Style and suggestions shown as a lightbulb without squiggles. |
| `Hidden` | Diagnostics that only drive a code fix or refactoring and should not be shown. |

### isEnabledByDefault

`true` unless the user says otherwise.
Opt-in rules (`false`) still need the AnalyzerReleases entry, with `Disabled` in its `Severity` column; note the opt-in status in the documentation.

### helpLinkUri

Set to the full URL of the rule's documentation file (from `doc-url`) when documentation is created.
Omit the argument when it is not.
Do not point at a page that does not exist.

### customTags

Pass a tag only when Roslyn or the IDE requires it for correct behaviour; otherwise omit the argument.

| Tag | Required when |
|-----|---------------|
| `WellKnownDiagnosticTags.CompilationEnd` | The diagnostic is reported from a `RegisterCompilationEndAction` callback. Without it the IDE does not show the diagnostic in live analysis and RS1037 warns. |
| `WellKnownDiagnosticTags.Unnecessary` | The diagnostic marks code that is unnecessary and should be faded in the IDE (unused usings, redundant casts). Must be combined with reporting `Unnecessary` locations properly. |
| `WellKnownDiagnosticTags.NotConfigurable` | The severity must not be changeable through `.editorconfig` or rule sets; used for diagnostics that guard correctness of generated code. Use sparingly. |
| `WellKnownDiagnosticTags.CustomObsolete` | The diagnostic represents an obsoletion and should be treated like `[Obsolete]` by the IDE. |

Never use `Compiler`, `Telemetry`, `AnalyzerException`, `Build`, or `EditAndContinue`; those are reserved for the compiler and the host.

A tag that `WellKnownDiagnosticTags` does not have, which the solution's own tooling reads, is a constant in `DiagnosticCustomTags.cs`.

## SuppressionDescriptor

```csharp
private static readonly SuppressionDescriptor TestClassesMayBePublic = new SuppressionDescriptor(
    id: SuppressionIds.TestClassesMayBePublic,
    suppressedDiagnosticId: "CA1515",
    justification: new LocalizableResourceString(nameof(Resources.TestClassesMayBePublicJustification), Resources.ResourceManager, typeof(Resources)));
```

- `suppressedDiagnosticId` is the ID of the other rule.
  Ask for it when the request does not say.
- `justification` is a full sentence explaining why that rule does not apply.
- List the field in `SupportedSuppressions`.
- There is no help link, category, severity or release tracking.

## Rules from Microsoft.CodeAnalysis.Analyzers

| Rule | Meaning |
|------|---------|
| RS1031, RS1032, RS1033 | Format of the title, message and description; see the table above. |
| RS1037 | A diagnostic reported at the end of the compilation lacks the `CompilationEnd` tag. |
| RS2000, RS2008 | The ID is not in the release tracking files, or there are none; see `references/analyzer-releases.md`. |
