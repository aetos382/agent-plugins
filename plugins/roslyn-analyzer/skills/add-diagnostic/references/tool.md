# The helper tool

Everything about running `tools/helper.cs` that only matters when something is unusual: how the command line has to be spelled, where it must be run from, what its output promises, and what to do when it will not start.
SKILL.md carries the invocation; this file carries the rest.

## What it is

`tools/helper.cs`, in the plugin's own directory, is a file-based C# app: `dotnet` compiles it on the first run and reuses the result afterwards.
It ships with these documents, so the two are always the same version.
It is what the workflow's correctness rests on: checking the layout, ID allocation and resx insertion are all "get this exactly right or corrupt the repository" work.
Do not reimplement a subcommand inline when it fails, and do not edit the files under `tools/` to get past an error.

## Spelling the command line

Keep the `--`: without it, `dotnet` claims `--help` and the other options it knows for itself, so `... doc-url --help` prints the help of `dotnet run` instead.
Everything after `--` is passed through untouched.
The tool carries one command group per skill, so `add-diagnostic` always comes before the subcommand; the `helper` function in SKILL.md already passes it.

Every path passed to a command is absolute.

Run the first call on its own.
Two first calls at the same time compile into the same directory, and a warning from the one that had to wait can land on stdout ahead of the JSON.
Once one call has finished, any number can run side by side.

## Where to run it

**Run it from the scratch directory**, not from anywhere inside the target repository; the `helper` function changes to it for the call alone.
`dotnet` resolves its SDK from the first `global.json` found in the working directory **or any ancestor of it**, so a pin at the repository root applies just as much when the working directory is several folders below it, and a pinned version that is not installed fails outright with "A compatible .NET SDK was not found".
For this reason every subcommand is told where to work by its arguments:

| Subcommand | Paths it takes |
|------------|----------------|
| `inspect` | `--path`: the repository |
| `next-id` | `--path`: the repository |
| `doc-url` | `--path`: the repository |
| `add-resx-entries` | `--resx`: the resx file to add to; `--entries`: the JSON file with the entries |

The constraint applies only to the tool; build the analyzer project itself from the repository, where its pinned SDK is the correct one.

## Two switches every dotnet command needs

Pass `-nodeReuse:false` to every `dotnet build` or `dotnet msbuild` the workflow runs, so no MSBuild worker process outlives it holding file locks.
`inspect` already does this internally.
The switch is spelled `-nodeReuse:false` or `-nr:false`; `/node-reuse:false` is rejected with MSB1001.

Export `DOTNET_CLI_UI_LANGUAGE=en` and `VSLANG=1033` at the top of **every** call that runs `dotnet`, not once at the start: each Bash call is a fresh shell that keeps the working directory and nothing else, so an export made in an earlier call is gone by the next one.
The SDK and MSBuild otherwise speak the machine's language, and these documents quote messages, such as "A compatible .NET SDK was not found", in English only, so a localized build log is one the workflow cannot match against anything written here.
The first covers the CLI, the second the MSBuild engine and the compilers it starts; the tool sets both for the processes it starts itself, which does not reach the commands the workflow runs.

## What the output promises

Every subcommand prints JSON on stdout, including for expected failures (`{"error": ..., "hint": ...}` with exit code 1) and for a mistyped command line, so read the output rather than guessing what it would return.
Paths in that JSON are relative to the repository root, except in the report of `add-resx-entries`; prefix the root before passing one back to a command, all of which take absolute paths.
Exit code 2 is a bug in the tool rather than a bad argument: the same two fields plus `"unexpected": true`, `exception` and `stackTrace`.
Re-running the same command will not help.

Directories that hold a Claude Code plugin are skipped, and `inspect` lists them under `excludedPluginDirectories`: the examples of a plugin look like definition files.
The tool also skips directories named `bin`, `obj`, `artifacts`, `TestResults`, `node_modules`, `.git` and `.vs`; only names below the repository root count, so where the repository is checked out makes no difference.
Worktrees and submodules inside the repository are skipped as well, since they are working trees of their own.

## When the SDK is too old

The tool needs the .NET SDK 10.0.300 or later, and an older one fails before anything is compiled.
It arrives as `error: Unrecognized directive 'include'` on 10.0.1xx and 10.0.2xx, and as a complaint about `helper.cs` itself on an SDK before 10, which cannot run a `.cs` file at all.
"A compatible .NET SDK was not found" is a different case: a `global.json` above the working directory pins a version that is not installed, so the call was not made from the scratch directory. Make it from there.
Otherwise include `dotnet --version` in the report: it is the machine that is short of a prerequisite, not the repository.

## When the tool does not build

`dotnet` restores the packages of the tool and compiles it on the first run.
When that fails, for whatever reason, the output is plain SDK text rather than the JSON above, ending in "The build failed."
Include the output in the report; do not re-run the command.
