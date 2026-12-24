# The helper tool

Everything about running `tools/helper.cs` that only matters when something is unusual: how the command line has to be spelled, where it must be run from, what its output promises, and what to do when it will not start.
SKILL.md carries the invocation; this file carries the rest.

## What it is

`tools/helper.cs`, in the plugin's own directory, is a file-based C# app: `dotnet` compiles it on the first run and reuses the result afterwards.
It ships with these documents, so the two are always the same version.
It is what the workflow's correctness rests on: convention detection, ID allocation and resx insertion are all "get this exactly right or corrupt the repository" work.
Do not reimplement a subcommand inline when it fails, and do not edit the files under `tools/` to get past an error.

## Spelling the command line

Keep the `--`: without it, `dotnet` claims `--help` and the other options it knows for itself, so `... doc-url --help` prints the help of `dotnet run` instead.
Everything after `--` is passed through untouched.
The tool carries one command group per skill, so `add-diagnostic` always comes before the subcommand; the `helper` function in SKILL.md already passes it.

Only `--doc` is repository-relative, because it becomes part of a URL; everything else is an absolute path.

Run the first call on its own.
Two first calls at the same time compile into the same directory, and a warning from the one that had to wait can land on stdout ahead of the JSON.
Once one call has finished, any number can run side by side.

## Where to run it

**Run it from the scratchpad**, not from anywhere inside the target repository.
Create it once and keep its absolute path in the run's notes, because the variable holding it does not survive to the next call either, and an empty one turns `cd` into a no-op that leaves the tool running wherever the previous call stopped.
`dotnet` resolves its SDK from the first `global.json` found in the working directory **or any ancestor of it**, so a pin at the repository root applies just as much when the working directory is several folders below it, and a pinned version that is not installed fails outright with "A compatible .NET SDK was not found".
Every subcommand takes the repository path as an argument for this reason.
The constraint applies only to the tool; build the analyzer project itself from the repository, where its pinned SDK is the correct one.

## Two switches every dotnet command needs

Pass `-nodeReuse:false` to every `dotnet build` or `dotnet msbuild` the workflow runs, so no MSBuild worker process outlives it holding file locks.
`find-conventions` already does this internally.
The switch is spelled `-nodeReuse:false` or `-nr:false`; `/node-reuse:false` is rejected with MSB1001.

Export `DOTNET_CLI_UI_LANGUAGE=en` and `VSLANG=1033` at the top of **every** call that runs `dotnet`, not once at the start: each Bash call is a fresh shell that keeps the working directory and nothing else, so an export made in an earlier call is gone by the next one.
The SDK and MSBuild otherwise speak the machine's language, and these documents name failures — MSB1001, CS0117, IDE0090, the NuGet codes below — in English only, so a localized build log is one the workflow cannot match against anything written here.
The first covers the CLI, the second the MSBuild engine and the compilers it starts; the tool sets both for the processes it starts itself, which does not reach the commands the workflow runs.

## What the output promises

Every subcommand prints JSON on stdout, including for expected failures (`{"error": ..., "hint": ...}` with exit code 1) and for a mistyped command line, so read the output rather than guessing what it would return.
Paths in that JSON are repository-relative, so prefix the repository root before passing one back to a command or opening it; only `--doc` takes a relative path.
Exit code 2 is a bug in the tool rather than a bad argument: the same two fields plus `"unexpected": true`, `exception` and `stackTrace`.
Report it and stop; re-running the same command will not help.

Exit code 0 is not a promise that the command saw everything it looked for.
`find-conventions` carries `rootDetected` and `rootError` for a repository it could not identify, and `scanErrors` for the directories it could not read; a field is null when nothing was found **or** when what would have been found was in one of those directories, and only these say which.
A command that reports per file — `add-resx-entries` — says the same thing per entry in `problems`, with exit code 1.

## When the SDK is too old

The tool needs the .NET SDK 10.0.300 or later, and an older one fails before anything is compiled, so the failure carries no `NU####` code and none of the rows below apply.
It arrives as `error: Unrecognized directive 'include'` on 10.0.1xx and 10.0.2xx, and as a complaint about `helper.cs` itself on an SDK before 10, which cannot run a `.cs` file at all.
"A compatible .NET SDK was not found" is a different case: a `global.json` above the working directory pins a version that is not installed, so the call was not made from the scratchpad. Make it from there.
Otherwise report it with `dotnet --version` and stop: it is the machine that is short of a prerequisite, not the repository.

## When a package will not resolve

The tool is compiled against a few NuGet packages, so its first run on a machine has to reach a feed that carries them.
When it cannot, the output is plain SDK text rather than the JSON above, ending in "The build failed."

The feeds are the ones the user's own NuGet configuration names.
When the plugin is checked into a repository instead of installed, that repository's `NuGet.config` applies as well, wherever the command is run from.

Which failure it is, is told by the `NU####` code rather than by the message around it: the codes are the same in every language, the prose is not.

| Code | What happened | What to do |
|------|---------------|------------|
| `NU1100`, `NU1101`, `NU1102`, `NU1103` | the configured feeds answered; none of them carries the package, or that version of it | Do not re-run the command. Report the package, the version and the feeds the message names, and stop: which feeds to use is the user's decision. |
| `NU1301`, `NU1302` | the feed itself could not be loaded — DNS, proxy, TLS, a 5xx from the source | Wait a few seconds and run the same command once more. When it fails again, report it and stop. |
| anything else, including HTTP 401 / 403 | not a case this file knows | Report it with the output and ask the user how to proceed. |

That single retry on `NU1301` / `NU1302` is the only waiting this workflow does.
Everywhere else, re-running is the user's decision: an agent that sleeps and retries on its own turns a clear failure into a session that looks busy while nothing is happening.
