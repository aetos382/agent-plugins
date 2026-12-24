using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Contoso.Analyzers;

/// <summary>
/// Shows where the DiagnosticDescriptor for a new diagnostic goes and how it is wired into
/// SupportedDiagnostics. The descriptor field carries the same name as the ID constant.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DisposableFieldAnalyzer : DiagnosticAnalyzer
{
    // One descriptor per diagnostic, named after the ID constant.
    // Title, message and description come from Resources.resx: {Name}Title, {Name}Message, {Name}Description.
    private static readonly DiagnosticDescriptor DisposableFieldShouldBeDisposed = new(
        id: DiagnosticIds.DisposableFieldShouldBeDisposed,
        title: new LocalizableResourceString(nameof(Resources.DisposableFieldShouldBeDisposedTitle), Resources.ResourceManager, typeof(Resources)),
        messageFormat: new LocalizableResourceString(nameof(Resources.DisposableFieldShouldBeDisposedMessage), Resources.ResourceManager, typeof(Resources)),
        category: DiagnosticCategories.Design,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: new LocalizableResourceString(nameof(Resources.DisposableFieldShouldBeDisposedDescription), Resources.ResourceManager, typeof(Resources)),
        helpLinkUri: "https://github.com/contoso/analyzers/blob/main/docs/rules/CTS1001.md");

    // A diagnostic reported from a compilation-end action must carry the CompilationEnd tag (RS1037).
    // Omit customTags entirely when nothing is required.
    private static readonly DiagnosticDescriptor AbstractTypeShouldNotHavePublicConstructor = new(
        id: DiagnosticIds.AbstractTypeShouldNotHavePublicConstructor,
        title: new LocalizableResourceString(nameof(Resources.AbstractTypeShouldNotHavePublicConstructorTitle), Resources.ResourceManager, typeof(Resources)),
        messageFormat: new LocalizableResourceString(nameof(Resources.AbstractTypeShouldNotHavePublicConstructorMessage), Resources.ResourceManager, typeof(Resources)),
        category: DiagnosticCategories.Design,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: new LocalizableResourceString(nameof(Resources.AbstractTypeShouldNotHavePublicConstructorDescription), Resources.ResourceManager, typeof(Resources)),
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    // ImmutableArray.Create is the portable form. A collection expression needs both LangVersion 12+ and a
    // System.Collections.Immutable carrying CollectionBuilderAttribute, which a bare netstandard2.0 project
    // may lack; switch to [ ... ] only when the project's own analyzers ask for it (IDE0303).
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(
            DisposableFieldShouldBeDisposed,
            AbstractTypeShouldNotHavePublicConstructor);

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        // Analysis registration goes here (out of scope for the add-diagnostic skill).
    }
}
