# Diagnostic ID Conventions

## Two parts of an ID

Every diagnostic has a **name** and a **value**.
Both are declared once, as a constant, in the IDs file:

```csharp
public const string DisposableFieldShouldBeDisposed = "CTS1001";
//                  ^ name                             ^ value
```

- The **name** is what code refers to (`DiagnosticIds.DisposableFieldShouldBeDisposed`), what the DiagnosticDescriptor field is called, and the stem of every resource name (`DisposableFieldShouldBeDisposedTitle`, `...Message`, `...Description`).
- The **value** is what users see (`CTS1001`), what goes in `AnalyzerReleases.*.md`, `.editorconfig`, `#pragma warning`, and the documentation file name.

## Naming the diagnostic

Write the name in PascalCase English as a **normative statement** about the code: what it *should*, *must*, *should not*, or *may* do.
The name reads as a rule, not as a description of the analyzer.

| Good | Why |
|------|-----|
| `DisposableFieldShouldBeDisposed` | States the rule. |
| `TaskShouldBeAwaited` | Short, normative. |
| `AbstractTypeShouldNotHavePublicConstructor` | Negative rule with `ShouldNot`. |
| `CancellationTokenShouldBeForwarded` | Names the subject first, then the obligation. |
| `AsyncMethodNameMustEndWithAsync` | `Must` for hard requirements (typically Error severity). |

| Avoid | Problem |
|-------|---------|
| `DisposableField` | Describes a subject, not a rule. |
| `DetectUndisposedFields` | Describes the analyzer's action. |
| `UndisposedFieldWarning` | Encodes severity, which can change. |
| `CTS1001Rule` | Encodes the value. |
| `Disposable_Field_Should_Be_Disposed` | Not PascalCase. |

Derive the name from the description the user gave: identify the subject (field, method, call, type), the obligation (should be X / should not Y), and drop everything else.
Prefer `Should` unless the diagnostic is an Error, where `Must` fits.
Keep names under roughly 50 characters; the resource names add up to 11 more.

## Choosing the prefix

One prefix serves the whole solution; `references/layout.md` has its form, and three letters are the convention.
Avoid prefixes owned by well-known analyzers: `CA`, `CS`, `IDE`, `RS`, `SA`, `MA`, `VSTHRD`, `SYSLIB`, `ASP`, `EF`, `BL`, `MVC`, `RZ`, `IL`, `CSE`.

## Categories

The leading digits of a diagnostic's number are its category number, so related rules are next to each other.
The first category gets 1, whatever it is called, and each new one the number after the highest.
After 9 comes 10, which makes the IDs of that category one digit longer: `ABC10001` lives next to `ABC1001`, and the shipped IDs stay as they are.

`next-id` decides both numbers from the rows under `### New Rules` in the `AnalyzerReleases.Shipped.md` and `AnalyzerReleases.Unshipped.md` of every project.
It continues after the highest number of the category and does not fill gaps, since an ID that has shipped is never used again.
A diagnostic that has shipped keeps its row when it is removed, so its constant can be deleted.
The category of a diagnostic that has shipped never changes, since its number stands for it.
To move the rule to another category, remove the diagnostic and add a new one, with an ID of that category.
No file records the suppression IDs that have shipped, so their constants stay in `SuppressionIds.cs` even when the suppression is removed.

## The definition files

```csharp
namespace Contoso.Analyzers;

public static class DiagnosticIds
{
    public const string DisposableFieldShouldBeDisposed = "CTS1001";
    public const string AbstractTypeShouldNotHavePublicConstructor = "CTS1002";

    public const string TaskShouldBeAwaited = "CTS2001";
}
```

- The files hold constants and no `#region`; the diagnostic IDs are in the order of their numbers.
- The value of every ID is a string literal, not put together from other constants.
- A new class is `public`, so that a code-fix project can use it through a project reference.
  In an existing file, keep the visibility it has.
- `DiagnosticCategories.cs` has one constant per category, named like the category.
- `DiagnosticCustomTags.cs` is only created for a tag that `WellKnownDiagnosticTags` does not have.

`examples/DiagnosticIds.cs`, `examples/SuppressionIds.cs`, `examples/DiagnosticCategories.cs` and `examples/DiagnosticCustomTags.cs` show each file.

## Suppressions

- The ID is the prefix, an `S` and a sequence number of its own: `CTSS0001` (`next-id --suppression`).
- The name states what is **allowed**, from the point of view of the suppressed rule: `TestClassesMayBePublic`, `EventHandlersMayBeUnused`.
