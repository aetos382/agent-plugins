using System.CommandLine;
using System.Text.Json.Nodes;

using Aetos.RoslynAnalyzer.Tools.Internal;

namespace Aetos.RoslynAnalyzer.Tools.AddDiagnostic;

/// <summary>
/// Reports where the rule page of a diagnostic goes and its URL for DiagnosticDescriptor.helpLinkUri. Neither is
/// configurable, see references/documentation.md.
/// </summary>
internal static class DocUrlCommand
{
    public static Command Create()
    {
        var path = new Option<string>("--path")
        {
            Description = "Absolute path to the repository, or any directory inside it.",
            Required = true,
        };
        var id = new Option<string>("--id")
        {
            Description = "The diagnostic ID, such as ABC1001.",
            Required = true,
        };

        var command = new Command("doc-url", "Reports the path of a rule page and its URL for helpLinkUri.");
        command.Options.Add(path);
        command.Options.Add(id);
        command.SetAction(parse => Run(parse.GetValue(path)!, parse.GetValue(id)!));
        return command;
    }

    private static int Run(string path, string id)
    {
        var root = Repo.GetRoot(path);
        if (!root.Detected)
        {
            return Json.Fail($"No repository at '{path}': {root.Error}", "Pass the absolute path of the repository as --path.");
        }

        if (GitInfo.ReadOrigin(root.Path) is not { } repository)
        {
            return Json.Fail(
                "The 'origin' remote is not a repository on github.com.",
                "Report this to the user. A rule page needs one, because its URL is built from it.");
        }

        if (GitInfo.ReadDefaultBranch(root.Path) is not { } branch)
        {
            return Json.Fail(
                "The default branch of 'origin' is not known in this clone.",
                "Ask the user to run `git remote set-head origin --auto`, then run doc-url again.");
        }

        var page = $"docs/rules/{id}.md";
        Json.Print(new JsonObject
        {
            ["page"] = page,
            ["url"] = $"https://github.com/{repository.Owner}/{repository.Name}/blob/{branch}/{page}",
        });
        return 0;
    }
}
