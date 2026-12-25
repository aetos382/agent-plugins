using System.CommandLine;

namespace Aetos.RoslynAnalyzer.Tools.AddDiagnostic;

internal static class AddDiagnosticCommand
{
    public static Command Create()
    {
        var command = new Command(
            "add-diagnostic",
            "Helpers for the add-diagnostic skill: layout check, ID allocation, "
            + "ordered resx insertion, and documentation URL resolution.");
        command.Subcommands.Add(InspectCommand.Create());
        command.Subcommands.Add(NextIdCommand.Create());
        command.Subcommands.Add(AddResxEntriesCommand.Create());
        command.Subcommands.Add(DocUrlCommand.Create());
        return command;
    }
}
