# The Layout the Skill Works On

The skill assumes a solution that started out empty and whose diagnostics were all added by this skill.
It does not adapt to any other layout.
When it meets something that does not fit, it stops and says what does not fit; correcting it is up to the user.
Some deviations, such as a missing package, show only when the project is built, after the edits: the skill then undoes its edits before it stops.
So that it can tell its edits from other changes, it does not start while the repository has uncommitted ones.

## Solution

A repository holds one solution, so everything below that is limited to one per solution is looked for in the whole repository.

| File | Contents | How many |
|------|----------|----------|
| `DiagnosticIds.cs` | Every diagnostic ID, each a `const string`, in the order of their numbers | At most one per solution |
| `SuppressionIds.cs` | Every suppression ID, each a `const string` | At most one per solution |
| `DiagnosticCategories.cs` | Every category, each a `const string` | At most one per solution |
| `DiagnosticCustomTags.cs` | The custom tags that `WellKnownDiagnosticTags` does not have, each a `const string`; most solutions have no such file | At most one per solution |

These definition files are recognized by name and are all in the same directory.
They have no syntax errors, such as the markers of an unresolved merge conflict.
That directory can belong to any project, or to none, since several projects may share the files.
Making them visible to a project, by a linked file or a project reference, is up to the user.

A definition file that does not exist yet is created when its first constant is added: next to the other definition files, or in the directory of the target project when there are none.

## Line endings

Text files have LF line endings, with rare exceptions.
Keeping them that way is not the job of this skill: it writes its own lines with LF, does not check the rest of a file, and does not convert it.

## IDs

The solution has one prefix of two to six uppercase letters, written `ABC` here.

| Kind | Form | Example |
|------|------|---------|
| Diagnostic | prefix, category number (1 to 99), three digits from 001 | `ABC1001`, `ABC10001` |
| Suppression | prefix, `S`, a sequence number of four digits from 0001 | `ABCS0001` |

The `S` of a suppression ID is not part of the prefix: `ABCS0001` is a suppression of the prefix `ABC`.
Both files use the same prefix.

Every ID in `DiagnosticIds.cs` has a row under `### New Rules` in the release tracking files of the project that reports it.
The projects of the solution share one numbering: over the rows of all of them, a category has one number and a number has one category.
The name of a category consists of English letters only, such as `ThreadSafety`.
Suppression IDs have no categories.
The constant of a suppression ID that has shipped is never deleted.

## Projects

The **target project** is the one whose analyzer, source generator or suppressor reports the diagnostic.
A solution can have several projects of that kind, and one is settled on before anything is written.
No project is in the directory of another project or below it; the skill does not check it.
The file name of a test project contains `.Test.` or `.Tests.`, such as `Contoso.Analyzers.Tests.csproj`; that is how the skill tells that it is not a target.

The build settings are the defaults of the MSBuild SDK [Aetos.Build.Sdk](https://github.com/aetos382/msbuild-sdks/blob/main/Sources/Aetos.Build.Sdk/README.md), such as `LangVersion` `latest`, nullable reference types and code style warnings in the build.
The code the skill writes follows them.
How a project gets them is up to the user, and the skill does not check it beforehand.

| Piece | Rule |
|-------|------|
| `DiagnosticDescriptor` | In the class that reports it, or in `DiagnosticDescriptors.cs` when the target project has that file. It refers to the ID, the category and any custom tag of the solution's own by constant. |
| Strings | The title, message and description of a diagnostic and the justification of a suppression are resources, never literals. |
| resx | `Resources.resx` in the project directory, with any number of culture files such as `Resources.ja.resx` next to it, and no other `.resx` file in the project. It is created when it does not exist. |
| Neutral language | The strings in `Resources.resx` are in American English, and the `NeutralLanguage` property of the project is `en-US`. Every other language has a culture file. |
| Resource class | `Resources`, in the root namespace of the project, generated from `Resources.resx` during the build by `Microsoft.CodeAnalysis.ResxSourceGenerator`. Referencing that package is up to the user, and the skill does not check it beforehand; without it, the build does not find `Resources`. |
| Release tracking | `AnalyzerReleases.Shipped.md` and `AnalyzerReleases.Unshipped.md` in the project directory. |

## Rule pages

Every diagnostic has a rule page at `docs/rules/<ID>.md`, listed in `docs/rules/README.md`; suppressions have none.
The help link of the descriptor is the URL of the page on GitHub, so the repository has an `origin` remote on github.com.
