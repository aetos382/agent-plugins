using System.Text.RegularExpressions;

namespace Aetos.RoslynAnalyzer.Tools.AddDiagnostic;

/// <summary>
/// A category of diagnostics. It owns the IDs whose number is its own number followed by three digits.
/// </summary>
internal sealed partial record Category(string Name, int Number)
{
    public const int MaxNumber = 99;

    private const int IdsPerCategory = 1000;

    [GeneratedRegex(@"^[A-Za-z]+\z")]
    private static partial Regex NameValue { get; }

    /// <summary>The number no ID gets; the first ID is the one after it.</summary>
    public int Low => this.Number * IdsPerCategory;

    public int High => this.Low + IdsPerCategory - 1;

    public static bool IsName(string name)
    {
        return NameValue.IsMatch(name);
    }

    /// <summary>The number of the category that owns an ID, from the number of the ID.</summary>
    public static int NumberOf(int idNumber)
    {
        return idNumber / IdsPerCategory;
    }
}
