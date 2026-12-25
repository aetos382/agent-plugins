using System;
using System.CommandLine;
using System.Linq;
using System.Text.Json.Nodes;

using Aetos.RoslynAnalyzer.Tools.Internal;

namespace Aetos.RoslynAnalyzer.Tools.AddDiagnostic;

/// <summary>Decides the next diagnostic or suppression ID of a solution. It writes nothing.</summary>
internal static class NextIdCommand
{
    private const int MaxSuppressionNumber = 9999;

    public static Command Create()
    {
        var path = new Option<string>("--path")
        {
            Description = "Absolute path to the repository, or any directory inside it.",
            Required = true,
        };
        var category = new Option<string?>("--category")
        {
            Description = "The category of a diagnostic. One without a header yet gets the next category number.",
        };
        var suppression = new Option<bool>("--suppression")
        {
            Description = "Decide a suppression ID, which has no category.",
        };
        var prefix = new Option<string?>("--prefix")
        {
            Description = "The prefix of every ID, without the S of a suppression. Needed only for the first ID of a solution.",
        };

        var command = new Command("next-id", "Decides the next diagnostic or suppression ID.");
        command.Options.Add(path);
        command.Options.Add(category);
        command.Options.Add(suppression);
        command.Options.Add(prefix);
        command.SetAction(parse => Run(
            parse.GetValue(path)!, parse.GetValue(category), parse.GetValue(suppression), parse.GetValue(prefix)));
        return command;
    }

    private static int Run(string path, string? category, bool suppression, string? givenPrefix)
    {
        if (suppression == category is not null)
        {
            return Json.Fail("Pass either --category or --suppression.", "A diagnostic has a category; a suppression has none.");
        }

        var root = Repo.GetRoot(path);
        if (root.Path is not { } rootPath)
        {
            return Json.Fail($"No repository at '{path}': {root.Error}", "Pass the absolute path of the repository as --path.");
        }

        var files = new DefinitionFiles(new RepoScan(rootPath));
        if (files.Problems.Count > 0)
        {
            return Json.Fail(string.Join(" ", files.Problems), DefinitionFiles.ProblemsHint);
        }

        if ((files.Prefix ?? givenPrefix) is not { } prefix)
        {
            return Json.Fail("The solution has no ID yet, so its prefix is not known.", "Ask the user for the prefix and pass it as --prefix.");
        }

        if (givenPrefix is not null && givenPrefix != prefix)
        {
            return Json.Fail($"The prefix of the solution is {prefix}, not {givenPrefix}.", "Leave out --prefix.");
        }

        if (!IdConst.IsPrefix(prefix))
        {
            return Json.Fail($"The prefix '{prefix}' is not two to six uppercase letters.", "Ask the user for another prefix.");
        }

        return suppression ? NextSuppression(files, prefix) : NextDiagnostic(files, prefix, category!);
    }

    private static int NextSuppression(DefinitionFiles files, string prefix)
    {
        var number = files.Suppressions.Select(i => i.Number).DefaultIfEmpty().Max() + 1;
        if (number > MaxSuppressionNumber)
        {
            return Json.Fail("Every suppression ID is taken.", DefinitionFiles.ProblemsHint);
        }

        Json.Print(new JsonObject { ["id"] = IdConst.FormatSuppression(prefix, number), ["prefix"] = prefix });
        return 0;
    }

    private static int NextDiagnostic(DefinitionFiles files, string prefix, string name)
    {
        if (!Category.IsName(name))
        {
            return Json.Fail($"The category name '{name}' is not made of English letters only.", "Pass a name such as Design or ThreadSafety.");
        }

        var existing = files.CategoryHeaders.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
        var category = existing
            ?? new Category(name, prefix, files.CategoryHeaders.Select(c => c.Number).DefaultIfEmpty().Max() + 1);
        if (category.Number > Category.MaxNumber)
        {
            return Json.Fail("Every category number is taken.", DefinitionFiles.ProblemsHint);
        }

        var number = files.Diagnostics.Select(i => i.Number)
            .Concat(files.ShippedIds.Select(id => IdConst.DiagnosticNumber(id, prefix)).OfType<int>())
            .Where(category.Owns).DefaultIfEmpty(category.Low).Max() + 1;
        if (number > category.High)
        {
            return Json.Fail($"Every ID of the category {category.Name} is taken.", DefinitionFiles.ProblemsHint);
        }

        Json.Print(new JsonObject
        {
            ["id"] = IdConst.FormatDiagnostic(prefix, number),
            ["prefix"] = prefix,
            ["category"] = category.Name,
            // To be written above the ID when the category is new.
            ["categoryHeader"] = category.Header,
            ["newCategory"] = existing is null,
        });
        return 0;
    }
}
