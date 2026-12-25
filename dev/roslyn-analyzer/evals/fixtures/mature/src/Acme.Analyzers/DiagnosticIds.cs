namespace Acme.Analyzers;

internal static class DiagnosticIds
{
    // Design (ACM1xxx)
    public const string AbstractTypeShouldNotHavePublicConstructor = "ACM1001";

    // Usage (ACM2xxx)
    public const string TaskShouldBeAwaited = "ACM2001";
}
