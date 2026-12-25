using System;
using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Northwind.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NorthwindAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor DisposableFieldShouldBeDisposed = new(
        DiagnosticIds.DisposableFieldShouldBeDisposed,
        "Disposable field should be disposed",
        "Field '{0}' holds a disposable value that is never disposed",
        DiagnosticCategories.Usage,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A field holding an IDisposable value keeps that value alive for the lifetime of its owner. Dispose it from the owner's own Dispose method.");

    private static readonly DiagnosticDescriptor CancellationTokenShouldBeForwarded = new(
        DiagnosticIds.CancellationTokenShouldBeForwarded,
        "CancellationToken should be forwarded",
        "Method '{0}' accepts a CancellationToken but does not pass it to '{1}'",
        DiagnosticCategories.Usage,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A method that accepts a CancellationToken and does not forward it to the calls it makes cannot be cancelled.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DisposableFieldShouldBeDisposed, CancellationTokenShouldBeForwarded];

    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
    }
}
