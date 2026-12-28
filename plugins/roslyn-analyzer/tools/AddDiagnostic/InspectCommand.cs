using System;
using System.Collections.Generic;
using System.CommandLine;
using System.Linq;
using System.Text.Json.Nodes;

using Aetos.RoslynAnalyzer.Tools.Internal;

namespace Aetos.RoslynAnalyzer.Tools.AddDiagnostic;

/// <summary>
/// Checks a solution against references/layout.md and prints what the skill needs to know about it. It infers
/// nothing: where the solution departs from the layout, it says so instead of reporting a guess.
/// </summary>
internal static class InspectCommand
{
    public static Command Create()
    {
        var path = new Option<string>("--path")
        {
            Description = "Absolute path to the repository, or any directory inside it.",
            Required = true,
        };

        var command = new Command("inspect", "Checks the layout of a solution and reports its IDs, categories and projects.");
        command.Options.Add(path);
        command.SetAction(parse => Run(parse.GetValue(path)!));
        return command;
    }

    private static int Run(string path)
    {
        var root = Repo.GetRoot(path);
        if (root.Path is not { } rootPath)
        {
            return Json.Fail($"No repository at '{path}': {root.Error}", "Pass the absolute path of the repository as --path.");
        }

        var scan = new RepoScan(rootPath);
        var files = new DefinitionFiles(scan);
        if (files.Problems.Count > 0)
        {
            return Json.Fail(string.Join(" ", files.Problems), DefinitionFiles.ProblemsHint);
        }

        // Without a prefix there is no diagnostic whose row could be missing.
        if (files.Prefix is { } prefix && new ReleaseFiles(scan, files, prefix).Problems is { Count: > 0 } problems)
        {
            return Json.Fail(string.Join(" ", problems), DefinitionFiles.ProblemsHint);
        }

        var projectFiles = scan.Files(rootPath, "*.csproj").Where(p => !ProjectInfo.IsTest(p)).Order(StringComparer.Ordinal).ToList();
        var evaluations = MsBuild.EvaluateAll(projectFiles);
        var projects = projectFiles
            .Select(p => new ProjectInfo(scan, p, evaluations[p]))
            .Where(p => p.IsCandidate);

        Json.Print(new JsonObject
        {
            ["root"] = rootPath.Replace('\\', '/'),
            ["prefix"] = files.Prefix,
            // Null until the first definition file exists, which then goes to the target project.
            ["definitionDirectory"] = files.Directory is { } directory ? scan.Rel(directory) : null,
            ["diagnosticIds"] = Describe(files.DiagnosticIds, "ids", Ids(files.Diagnostics)),
            ["suppressionIds"] = Describe(files.SuppressionIds, "ids", Ids(files.Suppressions)),
            ["categories"] = Describe(files.Categories, "values", Constants(files.Categories)),
            ["customTags"] = Describe(files.CustomTags, "values", Constants(files.CustomTags)),
            ["projects"] = Json.Array(projects.Select(p => (JsonNode?)p.ToJson())),
            ["excludedPluginDirectories"] = Json.Array(scan.VendoredPlugins.Select(scan.Rel)),
        });
        return 0;
    }

    private static JsonObject? Describe(DefinitionFile? file, string key, JsonObject constants)
    {
        return file is null ? null : new JsonObject { ["path"] = file.Path, [key] = constants };
    }

    private static JsonObject Ids(IEnumerable<IdConst> ids)
    {
        var result = new JsonObject();
        foreach (var id in ids)
        {
            result[id.Name] = id.Value;
        }

        return result;
    }

    private static JsonObject Constants(DefinitionFile? file)
    {
        var result = new JsonObject();
        foreach (var constant in file?.Source.ConstStrings() ?? [])
        {
            result[constant.Name] = constant.Value;
        }

        return result;
    }
}
