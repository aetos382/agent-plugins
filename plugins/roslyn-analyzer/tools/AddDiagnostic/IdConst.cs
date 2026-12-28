using System.Globalization;
using System.Text.RegularExpressions;

using Aetos.RoslynAnalyzer.Tools.Internal;

namespace Aetos.RoslynAnalyzer.Tools.AddDiagnostic;

/// <summary>
/// A constant holding an ID. <see cref="Prefix"/> is the solution's prefix, so it does not include the `S` of a
/// suppression ID.
/// </summary>
internal sealed partial record IdConst(string Name, string Value, int Line, string Prefix, int Number)
{
    [GeneratedRegex(@"^[A-Z]{2,6}\z")]
    private static partial Regex PrefixValue { get; }

    [GeneratedRegex(@"^(?<prefix>[A-Z]{2,6})(?<number>[1-9][0-9]?(?!000)[0-9]{3})\z")]
    private static partial Regex DiagnosticValue { get; }

    [GeneratedRegex(@"^(?<prefix>[A-Z]{2,6})S(?<number>[0-9]{4})\z")]
    private static partial Regex SuppressionValue { get; }

    public static bool IsPrefix(string prefix)
    {
        return PrefixValue.IsMatch(prefix);
    }

    public static string FormatDiagnostic(string prefix, int number)
    {
        return prefix + number.ToString(CultureInfo.InvariantCulture);
    }

    public static string FormatSuppression(string prefix, int number)
    {
        return prefix + "S" + number.ToString("D4", CultureInfo.InvariantCulture);
    }

    /// <summary>The number of a diagnostic ID, null when the value is not one with the prefix.</summary>
    public static int? DiagnosticNumber(string value, string prefix)
    {
        var match = DiagnosticValue.Match(value);
        return match.Success && match.Groups["prefix"].Value == prefix
            ? int.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture)
            : null;
    }

    /// <summary>
    /// Null when the value is not an ID of the kind. Which kind to expect comes from the file the constant is in,
    /// because the value alone does not tell: `ABCS1001` has the form of either.
    /// </summary>
    public static IdConst? Parse(ConstString constant, bool suppression)
    {
        var match = (suppression ? SuppressionValue : DiagnosticValue).Match(constant.Value ?? "");
        return match.Success
            ? new IdConst(
                constant.Name, constant.Value!, constant.Line, match.Groups["prefix"].Value,
                int.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture))
            : null;
    }
}
