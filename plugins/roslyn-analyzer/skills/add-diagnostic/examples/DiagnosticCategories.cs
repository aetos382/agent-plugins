namespace Contoso.Analyzers;

/// <summary>
/// Category strings passed to the DiagnosticDescriptor constructor.
/// Each category owns one category number in DiagnosticIds.
/// </summary>
public static class DiagnosticCategories
{
    public const string Design = "Design";
    public const string Usage = "Usage";
    public const string Performance = "Performance";
}
