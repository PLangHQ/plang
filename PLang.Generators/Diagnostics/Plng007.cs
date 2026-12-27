using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PLang.Generators.Diagnostics;

/// <summary>
/// PLNG007 — a filesystem's methods touch the disk and ask no permission, so only a path calls them: a use of one in any
/// file outside <c>PLang/app/type/item/path/</c> is an error, a call and a method handed on alike. Its folders
/// (<c>root</c>, <c>os</c>, <c>folder</c>) are paths, each asking for itself, and are anyone's to read.
/// </summary>
public static class Plng007
{
    public const string DiagnosticId = "PLNG007";

    public static readonly DiagnosticDescriptor Descriptor = new(
        id: DiagnosticId,
        title: "Only a path reaches the filesystem's methods",
        messageFormat: "{0}",
        category: "PLang.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A filesystem's methods touch the disk and ask no permission. Go through the path's own verb (Read, List, Stat, WriteBytes, Clear, ...), which asks first.");

    /// <summary>The methods a filesystem has: what is looked at is only a use of one of these names, so a build doesn't
    /// ask what every name in it means.</summary>
    public static readonly ISet<string> Names = new HashSet<string>(System.StringComparer.Ordinal)
    {
        "IsFile", "IsFolder", "Read", "Write", "Open", "Append", "Delete", "Link", "Mode", "Create", "List", "Move", "Copy",
        "Add", "Remove", "Stat",
    };

    public record struct Finding(string FilePath, int StartLine, int StartChar, int EndLine, int EndChar, string Message);

    private static bool IsScannedFile(string? filePath)
    {
        if (string.IsNullOrEmpty(filePath)) return false;
        var path = filePath!.Replace('\\', '/');
        return path.Contains("/PLang/app/") && !path.Contains("/PLang/app/type/item/path/")
            && !path.Contains("/obj/") && !path.EndsWith(".g.cs");
    }

    public static bool IsCandidate(SyntaxNode node)
        => node is IdentifierNameSyntax name && Names.Contains(name.Identifier.Text) && IsScannedFile(node.SyntaxTree.FilePath);

    public static Finding? Analyze(GeneratorSyntaxContext ctx)
    {
        var info = ctx.SemanticModel.GetSymbolInfo(ctx.Node);
        if ((info.Symbol ?? info.CandidateSymbols.FirstOrDefault()) is not IMethodSymbol method || !IsFilesystem(method.ContainingType)) return null;

        var span = ctx.Node.GetLocation().GetLineSpan();
        return new Finding(ctx.Node.SyntaxTree.FilePath, span.StartLinePosition.Line, span.StartLinePosition.Character,
            span.EndLinePosition.Line, span.EndLinePosition.Character,
            $"'{method.Name}' of the filesystem touches the disk and asks no permission: go through the path's own verb, which asks first");
    }

    private static bool IsFilesystem(INamedTypeSymbol? type)
    {
        for (; type != null; type = type.BaseType)
            if (type.Name is "this" && type.ContainingNamespace?.ToDisplayString() == "app.type.item.path.file.filesystem") return true;
        return false;
    }

    public static void Register(IncrementalGeneratorInitializationContext context)
    {
        var findings = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (n, _) => IsCandidate(n),
                transform: static (ctx, _) => Analyze(ctx))
            .Where(static f => f.HasValue)
            .Select(static (f, _) => f!.Value);
        context.RegisterSourceOutput(findings, static (spc, f) => spc.ReportDiagnostic(ToDiagnostic(f)));
    }

    public static Diagnostic ToDiagnostic(Finding f)
        => Diagnostic.Create(Descriptor, Location.Create(
            f.FilePath,
            Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(0, 0),
            new Microsoft.CodeAnalysis.Text.LinePositionSpan(
                new Microsoft.CodeAnalysis.Text.LinePosition(f.StartLine, f.StartChar),
                new Microsoft.CodeAnalysis.Text.LinePosition(f.EndLine, f.EndChar))), f.Message);
}
