#!/usr/bin/env dotnet
#:property PublishAot=false
#:package Microsoft.CodeAnalysis.Analyzers
#:package Microsoft.CodeAnalysis.CSharp
#:package System.CommandLine
#:include AddDiagnostic/AddDiagnosticCommand.cs
#:include AddDiagnostic/AddResxEntriesCommand.cs
#:include AddDiagnostic/Config.cs
#:include AddDiagnostic/DocUrlCommand.cs
#:include AddDiagnostic/FindConventionsCommand.cs
#:include AddDiagnostic/IdConst.cs
#:include AddDiagnostic/IdsFileText.cs
#:include AddDiagnostic/NextIdCommand.cs
#:include AddDiagnostic/ProjectInfo.cs
#:include Cli.cs
#:include Internal/CSharpSource.cs
#:include Internal/GitInfo.cs
#:include Internal/Json.cs
#:include Internal/MsBuild.cs
#:include Internal/Repo.cs
#:include Internal/ResxName.cs
#:include Internal/Shell.cs

// The helper tool the skills run, as a file-based app: dotnet helper.cs -- <skill> <subcommand> <options>
// The files are listed one by one because a glob in #:include turns off the SDK's build cache, and every call
// would then pay for a build.

return Aetos.RoslynAnalyzer.Tools.Cli.Run(args);
