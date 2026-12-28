using System;
using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Acme.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AcmeAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor AbstractTypeShouldNotHavePublicConstructor = new(
        DiagnosticIds.AbstractTypeShouldNotHavePublicConstructor,
        new LocalizableResourceString(nameof(Resources.AbstractTypeShouldNotHavePublicConstructorTitle), Resources.ResourceManager, typeof(Resources)),
        new LocalizableResourceString(nameof(Resources.AbstractTypeShouldNotHavePublicConstructorMessage), Resources.ResourceManager, typeof(Resources)),
        DiagnosticCategories.Design,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: new LocalizableResourceString(nameof(Resources.AbstractTypeShouldNotHavePublicConstructorDescription), Resources.ResourceManager, typeof(Resources)),
        helpLinkUri: "https://github.com/aetos382/acme-analyzers/blob/main/docs/rules/ACM1001.md");

    private static readonly DiagnosticDescriptor TaskShouldBeAwaited = new(
        DiagnosticIds.TaskShouldBeAwaited,
        new LocalizableResourceString(nameof(Resources.TaskShouldBeAwaitedTitle), Resources.ResourceManager, typeof(Resources)),
        new LocalizableResourceString(nameof(Resources.TaskShouldBeAwaitedMessage), Resources.ResourceManager, typeof(Resources)),
        DiagnosticCategories.Usage,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: new LocalizableResourceString(nameof(Resources.TaskShouldBeAwaitedDescription), Resources.ResourceManager, typeof(Resources)),
        helpLinkUri: "https://github.com/aetos382/acme-analyzers/blob/main/docs/rules/ACM2001.md");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [AbstractTypeShouldNotHavePublicConstructor, TaskShouldBeAwaited];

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
