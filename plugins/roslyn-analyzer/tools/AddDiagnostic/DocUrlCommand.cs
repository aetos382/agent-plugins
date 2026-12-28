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
        if (root.Path is not { } rootPath)
        {
            return Json.Fail($"No repository at '{path}': {root.Error}", "Pass the absolute path of the repository as --path.");
        }

        var origin = GitInfo.ReadOriginUrl(rootPath);
        if (origin.Output is not { } url)
        {
            return Json.Fail($"The URL of the 'origin' remote could not be read: {origin.Error}", "Report this to the user.");
        }

        if (GitInfo.ParseRemote(url) is not { } repository)
        {
            return Json.Fail(
                $"The 'origin' remote is not a repository on github.com: {GitInfo.WithoutCredentials(url)}",
                "Report this to the user. A diagnostic needs one, because the URL of its rule page is built from it.");
        }

        var page = $"docs/rules/{id}.md";
        Json.Print(new JsonObject
        {
            ["page"] = page,
            ["url"] = $"https://github.com/{repository.Owner}/{repository.Name}/blob/main/{page}",
        });
        return 0;
    }
}
