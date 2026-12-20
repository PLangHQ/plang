using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PLang.Generators.Diagnostics;

/// <summary>
/// PLNG006 — a value's change is its answer. A list or a dict never changes: <c>Add</c>, <c>Insert</c>, <c>Set</c>,
/// <c>SetAt</c>, <c>Put</c>, <c>Remove</c>, <c>RemoveAt</c>, <c>Reverse</c>, <c>Sort</c> answer the new value and leave
/// the one asked as it was. A call whose answer is thrown away — a statement on its own, awaited or not, or handed to
/// the discard (<c>_ = list.Add(x)</c>) — is a change that went nowhere. Fires when the receiver's type, as written,
/// is the value itself (<c>app.type.item.list.@this</c>, <c>list&lt;T&gt;</c>, <c>dict</c>); a program's structure
/// (a list's subclass: a goal's steps, an app's goals) changes in place and is out of scope by its type. A call a value
/// makes on itself (<c>RemoveAt(at);</c>, <c>this.Add(x);</c>) fires inside the value classes themselves, whose code
/// runs for every value; inside a structure's own class it is that structure's change, made in place. A member
/// answering <c>bool</c> is a question, not a change.
/// </summary>
public static class Plng006
{
    public const string DiagnosticId = "PLNG006";

    public static readonly DiagnosticDescriptor Descriptor = new(
        id: DiagnosticId,
        title: "A value's change is its answer",
        messageFormat: "{0}",
        category: "PLang.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A list or a dict never changes: its change members answer the new value. Keep the answer (x = x.Add(v)) or hand it on.");

    public record struct Finding(string FilePath, int StartLine, int StartChar, int EndLine, int EndChar, string Message);

    private static readonly HashSet<string> Changes = new()
    {
        "Add", "AddRaw", "Insert", "Set", "SetAt", "Put", "Remove", "RemoveAt", "Reverse", "Sort",
    };

    private static readonly HashSet<string> Values = new()
    {
        "app.type.item.list.@this", "app.type.item.list.@this<T>", "app.type.item.dict.@this",
    };

    /// <summary>Cheap prefilter: a statement, or a discard, holding a call named for a change.</summary>
    public static bool IsCandidate(SyntaxNode node)
        => Dropped(node)?.Expression switch
        {
            MemberAccessExpressionSyntax { Name.Identifier.ValueText: var name } => Changes.Contains(name),
            SimpleNameSyntax { Identifier.ValueText: var name } => Changes.Contains(name),
            _ => false,
        };

    // The call whose answer the node throws away: `x.Add(v);`, `await x.Add(v);`, `_ = x.Add(v);`.
    private static InvocationExpressionSyntax? Dropped(SyntaxNode node)
    {
        if (node is not ExpressionStatementSyntax { Expression: var expression }) return null;
        if (expression is AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: "_" } } discard)
            expression = discard.Right;
        if (expression is AwaitExpressionSyntax awaited) expression = awaited.Expression;
        return expression as InvocationExpressionSyntax;
    }

    public static Finding? Analyze(GeneratorSyntaxContext ctx)
    {
        var filePath = ctx.Node.SyntaxTree.FilePath;
        if (filePath.Replace('\\', '/').Contains("/obj/") || filePath.EndsWith(".g.cs")) return null;
        var call = Dropped(ctx.Node);
        if (call == null) return null;
        // the receiver as written: an expression, or none (an implicit this)
        var (written, self) = call.Expression switch
        {
            MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax } => (null, false),
            MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } access => (access.Expression, true),
            MemberAccessExpressionSyntax access => (access.Expression, false),
            SimpleNameSyntax => ((ExpressionSyntax?)null, true),
            _ => (null, false),
        };
        if (written == null && !self) return null;
        if (ctx.SemanticModel.GetSymbolInfo(call).Symbol is not IMethodSymbol method || method.ReturnsVoid || method.IsStatic) return null;
        if (!Values.Contains(method.ContainingType.OriginalDefinition.ToDisplayString())) return null;
        if (Question(method.ReturnType)) return null;
        // the value the call changes: the receiver's type, or for a call on itself the class the code is in
        var receiver = self
            ? ctx.SemanticModel.GetEnclosingSymbol(call.SpanStart)?.ContainingType
            : ctx.SemanticModel.GetTypeInfo(written!).Type as INamedTypeSymbol;
        if (receiver == null || !Values.Contains(receiver.OriginalDefinition.ToDisplayString())) return null;

        var span = ctx.Node.GetLocation().GetLineSpan();
        return new Finding(filePath, span.StartLinePosition.Line, span.StartLinePosition.Character,
            span.EndLinePosition.Line, span.EndLinePosition.Character,
            $"'{(written?.ToString() ?? "this")}.{method.Name}(…)' answers the changed {receiver.ContainingNamespace.Name} and its answer is dropped — "
            + $"{receiver.ToDisplayString()} never changes; keep the answer");
    }

    // A bool answer (bare or awaited) asks; it changes nothing the caller holds.
    private static bool Question(ITypeSymbol type)
        => type.SpecialType == SpecialType.System_Boolean
           || type is INamedTypeSymbol { IsGenericType: true, TypeArguments.Length: 1 } wrapped
              && wrapped.Name is "Task" or "ValueTask"
              && wrapped.TypeArguments[0].SpecialType == SpecialType.System_Boolean;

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
    {
        var location = Location.Create(
            f.FilePath,
            Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(0, 0),
            new Microsoft.CodeAnalysis.Text.LinePositionSpan(
                new Microsoft.CodeAnalysis.Text.LinePosition(f.StartLine, f.StartChar),
                new Microsoft.CodeAnalysis.Text.LinePosition(f.EndLine, f.EndChar)));
        return Diagnostic.Create(Descriptor, location, f.Message);
    }
}
