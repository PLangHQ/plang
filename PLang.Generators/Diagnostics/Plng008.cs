using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PLang.Generators.Diagnostics;

/// <summary>
/// PLNG008 — a place is the gate's yes (<c>app.type.item.path.file.place</c>), and all a filesystem's methods take: one made
/// anywhere but in the gate (<c>path/file/this.Authorize.cs</c>) or by a place for what is under it
/// (<c>path/file/place/this.cs</c>) would be a yes nobody gave, so it is an error.
/// </summary>
public static class Plng008
{
    public const string DiagnosticId = "PLNG008";

    public static readonly DiagnosticDescriptor Descriptor = new(
        id: DiagnosticId,
        title: "Only the gate makes a place",
        messageFormat: "A place is the gate's yes, and only the gate makes one: ask for it with the path's Authorize",
        category: "PLang.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A filesystem's methods take a place, which says the app may act there. Ask the path's Authorize, and act on the place it answers.");

    private const string Gate = "/PLang/app/type/item/path/file/this.Authorize.cs";
    private const string Place = "/PLang/app/type/item/path/file/place/this.cs";

    private static bool IsScannedFile(string? filePath)
    {
        if (string.IsNullOrEmpty(filePath)) return false;
        var path = filePath!.Replace('\\', '/');
        return path.Contains("/PLang/") && !path.EndsWith(Gate) && !path.EndsWith(Place)
            && !path.Contains("/obj/") && !path.EndsWith(".g.cs");
    }

    // a place is made of three things, so a build doesn't ask what every new in it makes
    public static bool IsCandidate(SyntaxNode node)
        => node is BaseObjectCreationExpressionSyntax { ArgumentList.Arguments.Count: 3 } && IsScannedFile(node.SyntaxTree.FilePath);

    private static bool IsPlace(ITypeSymbol? type)
        => type is { Name: "this" } && type.ContainingNamespace?.ToDisplayString() == "app.type.item.path.file.place";

    public static void Register(IncrementalGeneratorInitializationContext context)
    {
        var findings = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (n, _) => IsCandidate(n),
                transform: static (ctx, _) => IsPlace(ctx.SemanticModel.GetTypeInfo(ctx.Node).Type)
                    ? ctx.Node.GetLocation().GetLineSpan() : (FileLinePositionSpan?)null)
            .Where(static f => f.HasValue)
            .Select(static (f, _) => f!.Value);
        context.RegisterSourceOutput(findings, static (spc, f) => spc.ReportDiagnostic(
            Diagnostic.Create(Descriptor, Location.Create(f.Path, default, f.Span))));
    }
}
