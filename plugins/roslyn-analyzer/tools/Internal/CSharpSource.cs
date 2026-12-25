using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Aetos.RoslynAnalyzer.Tools.Internal;

/// <summary>
/// A `const string` declaration, with the line it is written on. The value is null when it is not a literal, such as
/// one put together from another constant.
/// </summary>
internal sealed record ConstString(string Name, string? Value, int Line);

/// <summary>
/// A parsed C# file. Everything the tool reads out of source goes through here, so a declaration written
/// inside a string, a comment or a disabled #if region is never mistaken for a real one.
/// </summary>
internal sealed class CSharpSource
{
    /// <summary>
    /// Preview accepts syntax newer than the language this tool is built with, so a repository on a later
    /// compiler still parses. No preprocessor symbols are defined, which means only the code an ordinary
    /// build would compile is reported: a constant under `#if DEBUG` is inside disabled text, not a
    /// declaration.
    /// </summary>
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview, DocumentationMode.None);

    /// <summary>
    /// Callers read a file once and pass that one string to several readers, so keying the parse on the
    /// string keeps a repository-wide scan to one syntax tree per file. Weak, because the tree is only
    /// worth keeping while the text it came from is still in use.
    /// </summary>
    private static readonly ConditionalWeakTable<string, CSharpSource> Parsed = [];

    private readonly SyntaxTree _tree;
    private readonly CompilationUnitSyntax _root;

    private CSharpSource(string text)
    {
        this._tree = CSharpSyntaxTree.ParseText(text, ParseOptions);
        this._root = (CompilationUnitSyntax)this._tree.GetRoot();
    }

    public static CSharpSource Parse([StringSyntax("c#")] string text)
    {
        return Parsed.GetValue(text, static t => new CSharpSource(t));
    }

    /// <summary>The first syntax error with its line, null when there is none.</summary>
    public (int Line, string Message)? SyntaxError()
    {
        return this._tree.GetDiagnostics().FirstOrDefault(d => d.Severity == DiagnosticSeverity.Error) is { } error
            ? (error.Location.GetLineSpan().StartLinePosition.Line + 1, error.GetMessage(CultureInfo.InvariantCulture))
            : null;
    }

    /// <summary>Every `const string`, in document order, whatever its accessibility.</summary>
    public IEnumerable<ConstString> ConstStrings()
    {
        foreach (var field in this._root.DescendantNodes().OfType<FieldDeclarationSyntax>())
        {
            if (!field.Modifiers.Any(SyntaxKind.ConstKeyword))
            {
                continue;
            }

            if (!IsString(field.Declaration.Type))
            {
                continue;
            }

            foreach (var variable in field.Declaration.Variables)
            {
                var value = (variable.Initializer?.Value as LiteralExpressionSyntax)?.Token.Value as string;
                yield return new ConstString(variable.Identifier.ValueText, value, this.LineOf(variable));
            }
        }
    }

    /// <summary>The `//` comments, in document order.</summary>
    public IEnumerable<string> SingleLineComments()
    {
        return this._root.DescendantTrivia().Where(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia))
            .Select(t => t.ToString());
    }

    /// <summary>
    /// Each class that declares base types, with those types as their simple names. Only a real base list
    /// counts, so a file that merely mentions DiagnosticAnalyzer is not reported as declaring one.
    /// </summary>
    public IEnumerable<(string Name, List<string> BaseTypes)> ClassesWithBaseTypes()
    {
        foreach (var declaration in this._root.DescendantNodes().OfType<ClassDeclarationSyntax>())
        {
            if (declaration.BaseList is null)
            {
                continue;
            }

            yield return (declaration.Identifier.ValueText,
                declaration.BaseList.Types.Select(t => SimpleName(t.Type)).OfType<string>().ToList());
        }
    }

    private int LineOf(SyntaxNode node)
    {
        return this._tree.GetLineSpan(node.Span).StartLinePosition.Line + 1;
    }

    private static bool IsString(TypeSyntax? type)
    {
        return SimpleName(type) is "string" or "String";
    }

    /// <summary>The name a type is written with, without its namespace or type arguments.</summary>
    private static string? SimpleName(TypeSyntax? type)
    {
        return type switch
        {
            PredefinedTypeSyntax predefined => predefined.Keyword.ValueText,
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            GenericNameSyntax generic => generic.Identifier.ValueText,
            QualifiedNameSyntax qualified => SimpleName(qualified.Right),
            AliasQualifiedNameSyntax alias => SimpleName(alias.Name),
            NullableTypeSyntax nullable => SimpleName(nullable.ElementType),
            _ => null,
        };
    }
}
