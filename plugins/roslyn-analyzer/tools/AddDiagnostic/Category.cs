using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

using Aetos.RoslynAnalyzer.Tools.Internal;

namespace Aetos.RoslynAnalyzer.Tools.AddDiagnostic;

/// <summary>
/// A category of diagnostics, as its header in DiagnosticIds.cs declares it: `// Design (ABC1xxx)`. The category
/// owns the IDs whose number is its own number followed by three digits.
/// </summary>
internal sealed partial record Category(string Name, string Prefix, int Number)
{
    public const int MaxNumber = 99;

    private const int IdsPerCategory = 1000;

    [GeneratedRegex(@"^//\s*(?<name>[A-Za-z]+)\s*\((?<prefix>[A-Z]{2,6})(?<number>[1-9][0-9]?)xxx\)\s*$")]
    private static partial Regex HeaderComment { get; }

    [GeneratedRegex(@"^[A-Za-z]+\z")]
    private static partial Regex NameValue { get; }

    /// <summary>The number no ID gets; the first ID is the one after it.</summary>
    public int Low => this.Number * IdsPerCategory;

    public int High => this.Low + IdsPerCategory - 1;

    public string Header => $"// {this.Name} ({this.Prefix}{this.Number.ToString(CultureInfo.InvariantCulture)}xxx)";

    /// <summary>Whether a header can have the name.</summary>
    public static bool IsName(string name)
    {
        return NameValue.IsMatch(name);
    }

    public bool Owns(int number)
    {
        return number > this.Low && number <= this.High;
    }

    public static List<Category> ReadHeaders(CSharpSource source)
    {
        return source.SingleLineComments()
            .Select(c => HeaderComment.Match(c))
            .Where(m => m.Success)
            .Select(m => new Category(
                m.Groups["name"].Value,
                m.Groups["prefix"].Value,
                int.Parse(m.Groups["number"].Value, CultureInfo.InvariantCulture)))
            .ToList();
    }
}
