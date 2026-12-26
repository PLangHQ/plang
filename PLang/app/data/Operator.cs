using System.Collections;
using System.Globalization;
using System.Threading.Tasks;
using Answer = global::app.data.@this<global::app.type.item.@bool.@this>;

namespace app.data;

/// <summary>
/// Represents a condition operator in PLang. Owns both the identity (which operator)
/// and the behavior (how to evaluate). Single source of truth — adding an operator
/// means adding one entry to the Registry.
/// Receives Data objects — unwraps to raw values only at the point of comparison.
/// Every operator answers a plang bool — true, false, or the developer's error
/// (<c>is foo</c>, ordering values that have no order) — never a thrown exception.
/// </summary>
[global::app.Attributes.PlangType("operator"), global::app.Attributes.Choice]
public sealed class Operator
{
    // Evaluators are async: a Data value may be IBooleanResolvable (a path,
    // whose truthiness is "does it exist" — I/O for the http scheme). The answer is
    // born with the evaluating context — an operand may be absent.
    private static readonly Dictionary<string, Func<data.@this?, data.@this?, actor.context.@this, Task<Answer>>> Registry =
        new(StringComparer.OrdinalIgnoreCase)
        {
            // Equality + ordering route through THE comparison entry (data.Compare —
            // rank picks the driver, the driver's typed hook compares) and this boundary
            // maps the sign-free Comparison per operator. The value never throws; the
            // boundary answers NotEqual-on-ordering and Incomparable with an error.
            // Every question has its negative beside it: the positive's answer inverted (an error
            // stays the error). The negation is the operator's, so a step never carries a flag
            // that flips its logic.
            ["=="] = Equal,
            ["!="] = Negated(Equal),
            [">"] = (l, r, c) => Ordered(l, r, c, ">", x => x == global::app.data.Comparison.Greater),
            ["<"] = (l, r, c) => Ordered(l, r, c, "<", x => x == global::app.data.Comparison.Less),
            [">="] = (l, r, c) => Ordered(l, r, c, ">=", x => x is global::app.data.Comparison.Greater or global::app.data.Comparison.Equal),
            ["<="] = (l, r, c) => Ordered(l, r, c, "<=", x => x is global::app.data.Comparison.Less or global::app.data.Comparison.Equal),
            ["contains"] = Contains,
            ["notcontains"] = Negated(Contains),
            ["startswith"] = StartsWith,
            ["notstartswith"] = Negated(StartsWith),
            ["endswith"] = EndsWith,
            ["notendswith"] = Negated(EndsWith),
            ["in"] = In,
            ["notin"] = Negated(In),
            // Emptiness is truthiness, asked of Left alone — "is not empty" is Left's own truth: what doesn't
            // exist, null, "", 0, false, [] and {} are empty. The value answers; there is no emptiness beside it.
            ["isempty"] = Negated((l, _, c) => Truth(l, c)),
            ["isnotempty"] = (l, _, c) => Truth(l, c),
            // `%x% is dict` / `is number` / `is item` — IS-A query against the
            // value-type lattice. The right operand is the PLang type name. `item`
            // is the apex (true for any value).
            ["is"] = IsType,
            ["isnot"] = Negated(IsType),
            // A failed operand is an error that passes through.
            ["and"] = (l, r, c) => Logical(l, r, c, and: true),
            ["or"] = (l, r, c) => Logical(l, r, c, and: false),
        };

    // Ordering boundary: Less/Equal/Greater answer by operator; NotEqual and
    // Incomparable have no honest order — an error, never a silent false.
    // A missing operand is refused: an operand left out, and a reference to nothing, whose read fails it
    // (`%event.guest% > 5` is VariableNotFound) — that failure is the answer. Only a filtered item's own field
    // it doesn't have (a NotFound Left, from where/any) is simply no match — optional data isn't ordered.
    private static async Task<Answer> Ordered(data.@this? l, data.@this? r, actor.context.@this context, string op,
        Func<global::app.data.Comparison, bool> map)
    {
        if (l == null || r is null or { IsInitialized: false })
            return Refused(context, $"cannot order a missing operand with '{op}'", "EvaluationError");
        if (!l.IsInitialized) return Answer(context, false);
        var c = await l.Compare(r);
        if (!l.Success) return Failed(l, context);
        if (!r.Success) return Failed(r, context);
        if (c is global::app.data.Comparison.NotEqual or global::app.data.Comparison.Incomparable)
            return Refused(context, $"cannot order '{l.Type.Name}' and '{r.Type.Name}' values with '{op}'", "EvaluationError");
        return Answer(context, map(c));
    }

    [app.Attributes.Choices]
    public static string[] Choices(actor.context.@this? context) => [.. Registry.Keys];

    [Out] public string Value { get; }
    public Func<data.@this?, data.@this?, actor.context.@this, Task<Answer>> Evaluate { get; }

    public Operator(string value)
    {
        if (!Registry.TryGetValue(value, out var eval))
            throw new ArgumentException(
                $"Unsupported operator: '{value}'. Valid: {string.Join(", ", Registry.Keys)}");
        Value = value.ToLowerInvariant();
        Evaluate = eval;
    }

    /// <summary>The operator asks of Left alone: emptiness takes no Right.</summary>
    public bool IsUnary => Value is "isempty" or "isnotempty";

    /// <summary>What's wrong with this operator's operands as written, or null: emptiness asks of Left
    /// alone; every other operator compares Left with a Right (<c>Right=null</c> written is a Right).</summary>
    public global::app.error.@this? Operands(bool right) =>
        IsUnary && right ? new global::app.error.@this($"'{Value}' asks of Left alone — leave Right out", "OperandExtra", 400)
        : !IsUnary && !right ? new global::app.error.@this(
            $"'{Value}' compares Left with Right, and Right is missing — for Left's own truth (is it true, does it exist, is it set) leave Operator out", "OperandMissing", 400)
        : null;

    public static implicit operator string(Operator op) => op.Value;
    public static implicit operator Operator(string s) => new(s);
    public override string ToString() => Value;

    // --- Helpers ---

    private static Answer Answer(actor.context.@this context, bool value)
        => context.Ok<global::app.type.item.@bool.@this>(value);

    private static Answer Refused(actor.context.@this context, string message, string key)
        => context.Error<global::app.type.item.@bool.@this>(new global::app.error.ServiceError(message, key, 400));

    // A failed operand's error is the answer.
    private static Answer Failed(data.@this operand, actor.context.@this context)
        => context.Error<global::app.type.item.@bool.@this>(operand.Error!);

    // The negation of an answer; an error stays the error.
    private static Answer Not(Answer answer, actor.context.@this context)
        => answer.Success ? Answer(context, !answer.ToBoolean()) : answer;

    // A negative operator: its positive, the answer inverted.
    private static Func<data.@this?, data.@this?, actor.context.@this, Task<Answer>> Negated(
        Func<data.@this?, data.@this?, actor.context.@this, Task<Answer>> positive)
        => async (l, r, c) => Not(await positive(l, r, c), c);

    private static Task<Answer> StartsWith(data.@this? l, data.@this? r, actor.context.@this c)
        => Worded(l, r, c, (s, v) => s.StartsWith(v, StringComparison.OrdinalIgnoreCase));

    private static Task<Answer> EndsWith(data.@this? l, data.@this? r, actor.context.@this c)
        => Worded(l, r, c, (s, v) => s.EndsWith(v, StringComparison.OrdinalIgnoreCase));

    private static Task<Answer> In(data.@this? l, data.@this? r, actor.context.@this c) => Contains(r, l, c);

    // Each side's own truth; the left decides when it can (false for and, true for or). A failed side is the answer.
    private static async Task<Answer> Logical(data.@this? l, data.@this? r, actor.context.@this context, bool and)
    {
        var left = await Truth(l, context);
        if (!left.Success || left.ToBoolean() != and) return left;
        return await Truth(r, context);
    }

    /// <summary>
    /// IS-A: does the left value's type satisfy the named type (right operand)? The right is the type's name read
    /// as a value (<see cref="data.@this.Held"/>: a formal <c>"ask"</c> is the word ask). The left follows its
    /// reference to the Data it names, unread (<c>%said% is ask</c> asks what %said% holds; a reference to nothing
    /// is no type: false), and that Data answers from its provenance chain — <c>%f% is file</c> never reads the
    /// file. Only a miss on a value not yet read (a file reference asked <c>is dict</c>) reads it, since that
    /// question examines the content. A type name the developer wrote that does not exist is their error.
    /// </summary>
    private static async Task<Answer> IsType(data.@this? left, data.@this? right, actor.context.@this context)
    {
        if (left == null || right == null) return Answer(context, false);
        // asked before the word is read: read, one from a variable looks like any text
        var isStep = right.Peek() is global::app.type.item.source { IsBuilt: true, HasVariable: false };
        var typeName = (await right.Held()).ToString();
        if (!right.Success) return Failed(right, context);
        if (string.IsNullOrWhiteSpace(typeName)) return Answer(context, false);
        // the value's own type first: a schema may have the name of one of plang's kinds. A file's name is asked by its
        // path, below: another folder may have one of that name
        if (left.Success && !global::app.type.schema.@this.IsFile(typeName)
            && await left.Follow(context) is { IsInitialized: true } held && held.Peek().Type.Is(typeName))
            return Answer(context, true);
        // the word names a type or a kind: the value answers which it is
        var types = context.App.type.list;
        if (!types.Contains(typeName) && !types.HasKind(typeName))
        {
            // else it names a schema's file, and a value is one only once a step made it so: nothing is read to ask
            var type = left.Success ? (await left.Follow(context)).Peek().Type : right.Peek().Type;
            try
            {
                if (await types.schema.Is(type, typeName, isStep, context) is not { } answer)
                    return Refused(context, $"Unknown type '{typeName}'", "UnknownType");
                return left.Success ? Answer(context, answer) : Failed(left, context);
            }
            catch (global::app.error.AppException unread) { return Failed(context.Error(unread.Error), context); }
        }
        if (!left.Success) return Failed(left, context);
        var value = await left.Follow(context);
        if (!value.IsInitialized) return Answer(context, false);
        if (value.Is(typeName, types)) return Answer(context, true);
        if (value.Peek() is { IsFinal: false })
        {
            // `is dict` on a reference not yet read examines its content: its value is read, a json source parsed
            // once and kept — then the value answers from its retained chain
            _ = await value.Value();
            if (!value.Success) return Failed(value, context);
            return Answer(context, value.Is(typeName, types));
        }
        return Answer(context, false);
    }

    /// <summary>
    /// A value's own truth, as an answer — a condition with no Operator, <c>isnotempty</c> (and, inverted,
    /// <c>isempty</c>), and each side of <c>and</c>/<c>or</c>. The value answers through the truthiness door
    /// (<see cref="data.@this.ToBooleanAsync"/>): what doesn't exist — a reference to nothing, an operand left
    /// out — is not truthy, with no error. A failed operand, failed before it was asked or on the way (a parse,
    /// a read), is the answer.
    /// </summary>
    public static async Task<Answer> Truth(data.@this? data, actor.context.@this context)
    {
        var truthy = data != null && await data.ToBooleanAsync();
        return data is { Success: false } ? Failed(data, context) : Answer(context, truthy);
    }

    // --- Equality ---

    private static async Task<Answer> Equal(data.@this? left, data.@this? right, actor.context.@this context)
    {
        // Each operand as it holds (Data.Held): a reference to nothing is null, so `%event.guest% == null` is
        // true; an operand whose read failed is the answer.
        var rv = right == null ? null : await right.Held();
        if (right is { Success: false }) return Failed(right, context);
        var lv = left == null ? null : await left.Held();
        if (left is { Success: false }) return Failed(left, context);
        // == true with non-bool left: the left's own truthiness, so a path answers
        // `if %path% exists` itself. A bool rides born-native as bool.@this.
        bool? rb = (rv as global::app.type.item.@bool.@this)?.Value;
        bool leftIsBool = lv is global::app.type.item.@bool.@this;
        if (rb != null && !leftIsBool)
        {
            bool leftTruthy = lv != null && await lv.AsBooleanAsync(context);
            return Answer(context, rb.Value ? leftTruthy : !leftTruthy);
        }

        if (lv == null || rv == null) return Answer(context, lv == null && rv == null);

        // THE comparison, on the values held; the equality boundary: Equal → true, Less/Greater/
        // NotEqual → false, Incomparable → error (dict == number has no honest answer).
        var c = await lv.Compare(rv, context);
        // named by what the values are — a slot's declared type (`item`) says nothing of what met
        if (c == global::app.data.Comparison.Incomparable)
            return Refused(context, $"'{lv!.Type.Name}' and '{rv!.Type.Name}' values cannot be compared with '=='", "EvaluationError");
        return Answer(context, c == global::app.data.Comparison.Equal);
    }

    // --- Collection/String operators ---

    // Membership — the ITEM owns the answer (text substring, list element
    // equality through THE comparison entry, dict key, directory listing).
    // Each side as it holds (Data.Held): a reference to nothing is null, which contains nothing; a side whose read
    // failed is the answer.
    private static async Task<Answer> Contains(data.@this? left, data.@this? right, actor.context.@this context)
    {
        if (left == null || right == null) return Answer(context, false);
        var container = await left.Held();
        if (!left.Success) return Failed(left, context);
        await right.Held();
        if (!right.Success) return Failed(right, context);
        return Answer(context, await container.Contains(right));
    }

    // How one text stands to another: startswith/endswith are text questions, so a non-text answers through its
    // canonical text form. Each side as it holds (Data.Held): a reference to nothing is null, which is no text; a side
    // whose read failed is the answer.
    private static async Task<Answer> Worded(data.@this? left, data.@this? right, actor.context.@this context,
        Func<string, string, bool> stands)
    {
        if (left == null || right == null) return Answer(context, false);
        var text = await left.Held();
        if (!left.Success) return Failed(left, context);
        var part = await right.Held();
        if (!right.Success) return Failed(right, context);
        return Answer(context, !text.IsNull && !part.IsNull && stands(await text.Letters(context), await part.Letters(context)));
    }
}
