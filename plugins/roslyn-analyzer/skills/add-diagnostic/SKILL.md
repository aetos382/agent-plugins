---
name: add-diagnostic
description: This skill should be used when the user asks to "add a diagnostic", "add a new rule", "add an analyzer rule", "create a DiagnosticDescriptor", "add a diagnostic ID", "register a new diagnostic", "add a suppression", "add a DiagnosticSuppressor", "診断を追加", "警告を追加", "アナライザーにルールを追加", "サプレッサーを追加", or describes a new warning, error, or suppression a Roslyn analyzer, source generator, or suppressor should report. Adds the ID constant, descriptor, its strings as resx entries, AnalyzerReleases.Unshipped.md row, and rule docs, in a solution with the layout this skill sets up. Not for implementing analysis logic, code fixes, or tests.
argument-hint: <what the diagnostic should report, in plain language>
allowed-tools: Read, Write, Edit, Glob, Grep, Bash, AskUserQuestion, TodoWrite
---

# Add a Diagnostic

Add everything a new diagnostic or suppression needs, short of the code that reports it:

| Piece | Diagnostic | Suppression |
|-------|------------|-------------|
| ID constant | `DiagnosticIds.cs` | `SuppressionIds.cs` |
| Category constant | `DiagnosticCategories.cs` | none |
| Descriptor | `DiagnosticDescriptor`, listed in `SupportedDiagnostics` | `SuppressionDescriptor`, listed in `SupportedSuppressions` |
| Strings, in every culture file | `{Name}Title`, `{Name}Message`, `{Name}Description` | `{Name}Justification` |
| Row in `AnalyzerReleases.Unshipped.md` | yes | no |
| Rule page and index row | yes | no |

`$ARGUMENTS` is a plain-language description of what to report.
When it is empty, ask for it before anything else.

## The layout is fixed

Read `references/layout.md` first.
The skill works only on a solution with that layout: one that started out empty and got all its diagnostics from this skill.

Anything that departs from it is a failure for the user to correct ("When something fails" below).
Do not adapt to the deviation, work around it, or offer to migrate the solution.
The helper tool finds most deviations; the same holds for one noticed while reading the code, such as a descriptor with literal strings.

## When something fails

There are two cases, whatever failed and whenever:

- **The run itself made a mistake**, such as a wrong argument or an error in the code it wrote: correct it and go on.
- **Anything else**, such as a deviation from the layout, a missing package or a tool that does not start: undo every edit and stop.
  Report what failed and what the user has to correct, and that no edit is left.
  Once it is corrected and committed, the request can be made again.

To undo the edits, run `git restore` on the files the run changed and delete the files it created.
Name each file, and leave every other one alone: the user may have been working on it in the meantime.
This is safe only because the run starts without uncommitted changes (Step 1).

## The helper tool

`tools/helper.cs` is a file-based C# app that ships with this plugin and needs the .NET SDK 10.0.300 or later.
Each Bash call starts a fresh shell, so repeat this preamble in every call that runs the tool or a build:

```bash
export DOTNET_CLI_UI_LANGUAGE=en VSLANG=1033    # these documents name errors in English
R="/absolute/path/to/the/repository"
S="/absolute/path/to/the/scratch/directory"     # created once, with mktemp -d
P="${CLAUDE_PLUGIN_ROOT}"                       # the plugin, two directories above this skill
helper() ( cd "$S" && dotnet "$P/tools/helper.cs" -- add-diagnostic "$@" )
```

```bash
helper inspect --path "$R"
helper next-id --path "$R" --category Usage
helper next-id --path "$R" --suppression
helper next-id --path "$R" --category Usage --prefix ABC    # the first ID of a solution
helper add-resx-entries --resx "$R/src/X/Resources.resx" --entries "$S/entries.json"
helper doc-url --path "$R" --id ABC1001
```

Run the first call on its own, since it compiles the tool.
Every command prints JSON; an `error` with a `hint` and exit code 1 is an expected failure, and the hint says what to do.
Paths in the output are relative to `root`, except in `add-resx-entries`.
`references/tool.md` covers a tool that does not start.

## Workflow

Track the steps as a todo list, so that an interrupted run shows how far it got.

### Step 1: Inspect the solution

Run `git -C "$R" status --porcelain` before anything else.
When it lists anything, untracked files included, stop and advise the user to commit the changes first.
Mention `git stash` only when no change adds a diagnostic or a suppression: a stashed ID is out of sight, so the next one would get the same number.
Do neither on your own.

Then run `inspect`.
An `error` is a deviation from the layout.

Then settle whether to add a diagnostic or a suppression.
Words such as "suppress" or "CA1515 is wrong for test classes" mean a suppression; otherwise it is a diagnostic.
Ask when it is unclear.

### Step 2: Choose the target project

The **target project** is the first of these that applies:

1. The project the request names.
2. The only entry of `projects[]`.
3. The only entry whose `classes` have a fitting `kind`: `analyzer` or `generator` for a diagnostic, `suppressor` for a suppression.

When none does, ask.
When `projects[]` is empty, or the target has an entry in `problems`, that is a deviation from the layout.

Read the target project's existing descriptors, if any, and look for the same rule among the existing IDs.
When one exists under the same or another name, say so and ask how to go on.

### Step 3: Design

Draft all of it before asking anything:

1. **Name**: a PascalCase normative statement, as `references/id-conventions.md` describes.
2. **Category** (diagnostics): an existing one when it fits, else a new one.
3. **Severity** (diagnostics), or the ID of the suppressed rule (suppressions).
4. **Strings**: as `references/descriptors.md` describes, with the arguments of the message.
5. **Reporting class**: an existing one when the rule belongs there, else the name of a new one.

Show the draft as a table and ask, in one round, only what the request leaves open.
The prefix, two to six uppercase letters, is among the questions when `prefix` is null and the request does not give one.

### Step 4: Decide the ID

Run `next-id`, and for a diagnostic `doc-url` with that ID.
They write nothing.

### Step 5: Edit

Follow the existing indentation and byte order mark of each file; a new file takes them from a neighbor of the same kind.
End every new line with LF, whatever the rest of the file has.

1. **ID**: add the constant to `DiagnosticIds.cs` in the order of the numbers, or at the end of `SuppressionIds.cs`.
2. **Category**: when `DiagnosticCategories.cs` has no constant for it, add one.
3. **Custom tags**: only when the rule needs one (`references/descriptors.md`).
4. **Strings**: write the entries of each culture to a JSON file and run `add-resx-entries` once per culture file.
   `references/resources.md` covers a new file, the languages and the comments.
5. **Descriptor**: add it, and list it in `SupportedDiagnostics` or `SupportedSuppressions` (`references/descriptors.md`).
   A new class starts from `examples/AnalyzerWithDescriptor.cs` or `examples/SuppressorWithDescriptor.cs`, without any analysis logic.
   `helpLinkUri` is the `url` that `doc-url` reported.
6. **Release tracking** (diagnostics): build the target project before adding the row.
   It has to compile, since neither rule reports an ID that cannot be resolved, and to report RS2000 or RS2008 on the new ID, which proves that tracking runs.
   Then add the row (`references/analyzer-releases.md`).
7. **Rule page** (diagnostics): add the page and its index row (`references/documentation.md`).

Definition files that do not exist yet go to `definitionDirectory`, or to the directory of the target project when that is null.
Start them from `examples/`, with the namespace of the project and none of the sample constants.

### Step 6: Verify

- Run `inspect` again: it has to succeed and list the new ID.
- Build the target project with `dotnet build <csproj> -nodeReuse:false`, from inside the repository, and fix the warnings the new code causes.

Not every build error is a mistake in the new code.
These come from the project, so they are for the user to correct:

- A definition class cannot be found (CS0103 or CS0122): the project does not see the file.
- `Resources` cannot be found: the project does not reference `Microsoft.CodeAnalysis.ResxSourceGenerator`.
- A language feature is not available (CS8370, CS8400 and the like): the `LangVersion` of the project is not `latest`.

### Step 7: Report

List the ID and name, the files changed, and the help link.
Name what is left to the user: the analysis or suppression logic, and tests.

End by recommending to commit the changes now, and ask whether to do it; commit only when the user agrees.
Give the reason: the next diagnostic cannot be added before that, and stashing the changes instead would give it the same ID.

## Rules that always hold

- The descriptor field, the ID constant and the resource names share one name.
- Never renumber or reuse an ID.
- Never change the category of a diagnostic that has shipped.
- Never edit a project file to make a definition file visible or to add a package.
- Do not implement analysis logic, code fixes or tests.

## References

- **`references/layout.md`**: the layout every other file takes for granted.
- **`references/id-conventions.md`**: names, categories and the definition files.
- **`references/descriptors.md`**: descriptors, the format of the strings, severities, custom tags.
- **`references/resources.md`**: resx files and `add-resx-entries`.
- **`references/analyzer-releases.md`**: release tracking.
- **`references/documentation.md`**: rule pages and help links.
- **`references/tool.md`**: a helper tool that does not start.

## Examples

- `examples/DiagnosticIds.cs`, `examples/SuppressionIds.cs`, `examples/DiagnosticCategories.cs`, `examples/DiagnosticCustomTags.cs`
- `examples/AnalyzerWithDescriptor.cs`, `examples/SuppressorWithDescriptor.cs`
- `examples/resx-entries.json`, `examples/resx-entries.ja.json`
- `examples/AnalyzerReleases.Shipped.md`, `examples/AnalyzerReleases.Unshipped.md`
- `examples/rule-doc-template.md`, `examples/rules-index-template.md`
