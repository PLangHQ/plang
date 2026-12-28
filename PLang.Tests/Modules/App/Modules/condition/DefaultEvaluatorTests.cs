using app.type.item.variable;
using app.module.condition;
using Operator = global::app.data.Operator;
using app.module.condition.code;

namespace PLang.Tests.App.Modules.condition;

public class DefaultEvaluatorTests : System.IAsyncDisposable
{
    private readonly Default _eval = new();
    private readonly global::app.@this _app = global::PLang.Tests.Parent.App("/tmp/defeval-" + System.Guid.NewGuid().ToString("N")[..6]).Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await _app.DisposeAsync();

    private Data D(object? value) => value == null ? new Data("", context: _app.actor.list.User.Context) : _app.actor.list.User.Context.Ok(value);

    private Task<global::app.data.@this<global::app.type.item.@bool.@this>> Eval(object? left, string op, object? right)
        => _eval.Evaluate(new Compare(_app.actor.list.User.Context) { Left = D(left), Operator = _app.actor.list.User.Context.Ok<global::app.type.item.choice.@this<Operator>>((global::app.type.item.choice.@this<Operator>)new Operator(op)), Right = D(right) });

    private Task<global::app.data.@this<global::app.type.item.@bool.@this>> EvalIf(object? left, string op = "==", object? right = null)
        => _eval.Evaluate(new If(_app.actor.list.User.Context) { Left = D(left), Operator = _app.actor.list.User.Context.Ok<global::app.type.item.choice.@this<Operator>>((global::app.type.item.choice.@this<Operator>)new Operator(op)), Right = D(right) });

    private bool IsTrue(global::app.data.@this<global::app.type.item.@bool.@this> result) => result.Success && (result.Peek() as global::app.type.item.@bool.@this)?.Value == true;
    private bool IsFalse(global::app.data.@this<global::app.type.item.@bool.@this> result) => result.Success && (result.Peek() as global::app.type.item.@bool.@this)?.Value == false;

    // --- Evaluate() — All Operators ---

    [Test] public async Task Evaluate_Equals_SameInts() => await Assert.That(IsTrue(await Eval(5, "==", 5))).IsTrue();
    [Test] public async Task Evaluate_Equals_DifferentInts() => await Assert.That(IsFalse(await Eval(5, "==", 10))).IsTrue();
    [Test] public async Task Evaluate_NotEquals_Different() => await Assert.That(IsTrue(await Eval(5, "!=", 10))).IsTrue();
    [Test] public async Task Evaluate_NotEquals_Same() => await Assert.That(IsFalse(await Eval(5, "!=", 5))).IsTrue();
    [Test] public async Task Evaluate_GreaterThan_LeftBigger() => await Assert.That(IsTrue(await Eval(10, ">", 5))).IsTrue();
    [Test] public async Task Evaluate_GreaterThan_Equal() => await Assert.That(IsFalse(await Eval(5, ">", 5))).IsTrue();
    [Test] public async Task Evaluate_LessThan_LeftSmaller() => await Assert.That(IsTrue(await Eval(3, "<", 5))).IsTrue();
    [Test] public async Task Evaluate_LessThan_Equal() => await Assert.That(IsFalse(await Eval(5, "<", 5))).IsTrue();
    [Test] public async Task Evaluate_GreaterOrEqual_Equal() => await Assert.That(IsTrue(await Eval(5, ">=", 5))).IsTrue();
    [Test] public async Task Evaluate_GreaterOrEqual_Smaller() => await Assert.That(IsFalse(await Eval(3, ">=", 5))).IsTrue();
    [Test] public async Task Evaluate_LessOrEqual_Equal() => await Assert.That(IsTrue(await Eval(5, "<=", 5))).IsTrue();

    [Test] public async Task Evaluate_Contains_Present() => await Assert.That(IsTrue(await Eval("hello world", "contains", "world"))).IsTrue();
    [Test] public async Task Evaluate_Contains_Absent() => await Assert.That(IsFalse(await Eval("hello world", "contains", "xyz"))).IsTrue();
    [Test] public async Task Evaluate_Contains_CaseInsensitive() => await Assert.That(IsTrue(await Eval("hello world", "contains", "WORLD"))).IsTrue();

    [Test]
    public async Task Evaluate_Contains_CollectionElement()
    {
        var list = new List<object> { 1, 2, 3 };
        await Assert.That(IsTrue(await Eval(list, "contains", 2))).IsTrue();
    }

    [Test]
    public async Task Evaluate_Contains_CollectionMissing()
    {
        var list = new List<object> { 1, 2, 3 };
        await Assert.That(IsFalse(await Eval(list, "contains", 99))).IsTrue();
    }

    [Test]
    public async Task Evaluate_Contains_MixedNumeric_IntInLongList()
    {
        var list = new List<object> { 5L, 10L, 15L };
        await Assert.That(IsTrue(await Eval(list, "contains", (int)5))).IsTrue();
    }

    [Test]
    public async Task Evaluate_Contains_MixedNumeric_LongInIntList()
    {
        var list = new List<object> { 1, 2, 3 };
        await Assert.That(IsTrue(await Eval(list, "contains", 2L))).IsTrue();
    }

    [Test]
    public async Task Evaluate_In_MixedNumeric_IntInLongList()
    {
        var list = new List<object> { 5L, 10L, 15L };
        await Assert.That(IsTrue(await Eval((int)5, "in", list))).IsTrue();
    }

    [Test]
    public async Task Evaluate_In_MixedNumeric_LongInIntList()
    {
        var list = new List<object> { 1, 2, 3 };
        await Assert.That(IsTrue(await Eval(2L, "in", list))).IsTrue();
    }

    [Test] public async Task Evaluate_StartsWith_Match() => await Assert.That(IsTrue(await Eval("hello world", "startswith", "hello"))).IsTrue();
    [Test] public async Task Evaluate_StartsWith_NoMatch() => await Assert.That(IsFalse(await Eval("hello world", "startswith", "world"))).IsTrue();
    [Test] public async Task Evaluate_EndsWith_Match() => await Assert.That(IsTrue(await Eval("hello world", "endswith", "world"))).IsTrue();

    [Test]
    public async Task Evaluate_In_Present()
    {
        var list = new List<object> { 1, 2, 3 };
        await Assert.That(IsTrue(await Eval(2, "in", list))).IsTrue();
    }

    [Test]
    public async Task Evaluate_In_Absent()
    {
        var list = new List<object> { 1, 2, 3 };
        await Assert.That(IsFalse(await Eval(5, "in", list))).IsTrue();
    }

    [Test] public async Task Evaluate_IsEmpty_EmptyList() => await Assert.That(IsTrue(await Eval(new List<object>(), "isempty", null))).IsTrue();
    [Test] public async Task Evaluate_IsEmpty_NonEmpty() => await Assert.That(IsFalse(await Eval(new List<object> { 1 }, "isempty", null))).IsTrue();
    [Test] public async Task Evaluate_IsEmpty_Null() => await Assert.That(IsTrue(await Eval(null, "isempty", null))).IsTrue();

    // --- Logical ---

    [Test] public async Task Evaluate_And_BothTrue() => await Assert.That(IsTrue(await Eval(true, "and", true))).IsTrue();
    [Test] public async Task Evaluate_And_OneFalse() => await Assert.That(IsFalse(await Eval(true, "and", false))).IsTrue();
    [Test] public async Task Evaluate_Or_BothFalse() => await Assert.That(IsFalse(await Eval(false, "or", false))).IsTrue();
    [Test] public async Task Evaluate_Or_OneTrue() => await Assert.That(IsTrue(await Eval(true, "or", false))).IsTrue();

    // --- Type normalization ---

    [Test] public async Task Evaluate_IntVsLong() => await Assert.That(IsTrue(await Eval((int)5, "==", (long)5))).IsTrue();
    [Test] public async Task Evaluate_IntVsDouble() => await Assert.That(IsTrue(await Eval((int)5, ">", (double)4.5))).IsTrue();
    [Test] public async Task Evaluate_StringVsInt() => await Assert.That(IsTrue(await Eval("5", "==", 5))).IsTrue();
    [Test] public async Task Evaluate_NullEqualsNull() => await Assert.That(IsTrue(await Eval(null, "==", null))).IsTrue();
    [Test] public async Task Evaluate_NullNotEqualsValue() => await Assert.That(IsTrue(await Eval(null, "!=", 5))).IsTrue();
    // Ordering a null: the boundary errors (anything vs null is Equal/NotEqual —
    // equality-comparable but never ordered), surfaced as an EvaluationError result.
    [Test] public async Task Evaluate_NullGreaterThan() => await Assert.That((await Eval(null, ">", 5)).Success).IsFalse();
    [Test] public async Task Evaluate_StringEquality_CaseInsensitive() => await Assert.That(IsTrue(await Eval("Hello", "==", "hello"))).IsTrue();

    [Test]
    public async Task Evaluate_UnsupportedOperator_ThrowsOnConstruction()
    {
        await Assert.That(() => new Operator("xor")).ThrowsException()
            .WithMessageMatching("*Unsupported operator*");
    }

    [Test]
    public async Task Evaluate_NonComparable_GreaterThan_ReturnsError()
    {
        var result = await Eval(new object(), ">", 5);
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("EvaluationError");
    }

    [Test] public async Task Evaluate_UnknownNumericType() => await Assert.That(IsTrue(await Eval((ushort)5, "==", (ushort)5))).IsTrue();

    // --- Truthy via == true: bool left checks value, non-bool left checks IsInitialized ---

    [Test] public async Task Truthy_BoolTrue_IsTrue() => await Assert.That(IsTrue(await EvalIf(true, "==", true))).IsTrue();
    [Test] public async Task Truthy_BoolFalse_IsFalse() => await Assert.That(IsFalse(await EvalIf(false, "==", true))).IsTrue();
    [Test] public async Task Truthy_Int_IsInitialized() => await Assert.That(IsTrue(await EvalIf(42, "==", true))).IsTrue();
    [Test] public async Task Truthy_String_IsInitialized() => await Assert.That(IsTrue(await EvalIf("hello", "==", true))).IsTrue();
    [Test] public async Task Truthy_Null_NotInitialized() => await Assert.That(IsFalse(await EvalIf(null, "==", true))).IsTrue();

    // --- `is <type>` — the name resolves through the value's own registry ---

    [Test] public async Task Is_UnknownTypeName_IsThePlangErrorUnknownType()
    {
        var result = await EvalIf("hello", "is", "foo");
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("UnknownType");
        await Assert.That(result.Error!.Message).Contains("Unknown type 'foo'");
    }

    [Test] public async Task GreaterThan_DictAndNumber_IsTheReturnedOrderingError()
    {
        var dict = global::PLang.Tests.Shared.Make.Dict(new Dictionary<string, object?> { ["a"] = 1 }, _app.actor.list.User.Context);
        var result = await EvalIf(dict, ">", 5);
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("EvaluationError");
        await Assert.That(result.Error!.Message).Contains("cannot order 'dict'");
    }

    // `is file` answers from the reference's type, never reading the file: a file no read could open still is one
    [Test] public async Task Is_File_AnswersWithoutReadingTheFile()
    {
        var ctx = _app.actor.list.User.Context;
        var missing = new global::app.type.item.file.@this(global::app.type.item.path.@this.Resolve("/not-there.json", ctx), ctx);
        await Assert.That(IsTrue(await EvalIf(missing, "is", "file"))).IsTrue();
    }

    // Numbers compare at %!math.setting.equal.digits% significant digits (15) when a binary float is in it: equality and
    // order from one answer
    private static global::app.type.item.number.@this Sum
        => NumberOps.Add(global::app.type.item.number.@this.Parse("0.1")!, global::app.type.item.number.@this.Parse("0.2")!, NumberOps.Lenient);

    [Test] public async Task PointOnePlusPointTwo_EqualsPointThree()
        => await Assert.That(IsTrue(await EvalIf(Sum, "==", global::app.type.item.number.@this.Parse("0.3")))).IsTrue();

    [Test] public async Task PointOnePlusPointTwo_IsNotGreaterThanPointThree()
        => await Assert.That(IsFalse(await EvalIf(Sum, ">", global::app.type.item.number.@this.Parse("0.3")))).IsTrue();

    [Test] public async Task NearlyOne_EqualsOne()
        => await Assert.That(IsTrue(await EvalIf(global::app.type.item.number.@this.Parse("1.0000000000000002"), "==", 1))).IsTrue();

    [Test] public async Task ZeroDigits_IsExact()
    {
        var set = _app.actor.list.User.Setting.Set("app.module.math.setting.equal.digits", _app.actor.list.User.Context.Ok(0));
        await set.IsSuccess();
        await Assert.That(IsFalse(await EvalIf(Sum, "==", global::app.type.item.number.@this.Parse("0.3")))).IsTrue();
    }

    // More digits than an int holds overflow in the comparison itself: the failure names each side by its plang type.
    // The sides are of two types, so neither can stand in for the other.
    [Test] public async Task AComparisonThatOverflows_NamesEachSidesPlangType()
    {
        await (_app.actor.list.User.Setting.Set("app.module.math.setting.equal.digits", _app.actor.list.User.Context.Ok(3000000000L))).IsSuccess();

        var result = await EvalIf("0.5", ">", 0.25);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("EvaluationError");
        await Assert.That(result.Error.Message).Contains("'0.5' (text) > '0.25' (number)");
    }

    [Test] public async Task ASort_OfNumbersEqualAtTheDigits_KeepsTheirOrder()
    {
        var ctx = _app.actor.list.User.Context;
        var first = global::app.type.item.number.@this.Parse("0.30000000000000004")!;
        var second = global::app.type.item.number.@this.Parse("0.3")!;
        var list = new global::app.type.item.list.@this(new global::app.type.item.@this[] { first, second, global::app.type.item.number.@this.Parse("0.1")! }, _app.type.list["list"]);
        var sorted = await (await list.Sort(null, false, ctx)).Value() as global::app.type.item.list.@this;
        var order = sorted!.Items(ctx).Select(d => d.Peek()).ToList();
        await Assert.That(order[1]).IsSameReferenceAs(first);
        await Assert.That(order[2]).IsSameReferenceAs(second);
    }

    [Test] public async Task Is_AliasName_ResolvesToItsType()
        => await Assert.That(IsTrue(await EvalIf("hello", "is", "string"))).IsTrue();

    // --- `is <kind>` — a word that names no type is a kind, and the value answers by its own ---

    // a number is every size it fits: 5 is int (and integer) and long; 2.5 is decimal and no integer kind
    [Test] public async Task Is_ANumbersKind_IsEverySizeItFits()
    {
        await Assert.That(IsTrue(await EvalIf(5L, "is", "int"))).IsTrue();
        await Assert.That(IsTrue(await EvalIf(5L, "is", "integer"))).IsTrue();
        await Assert.That(IsTrue(await EvalIf(5L, "is", "long"))).IsTrue();
        await Assert.That(IsTrue(await EvalIf(2.5m, "is", "decimal"))).IsTrue();
        await Assert.That(IsFalse(await EvalIf(2.5m, "is", "int"))).IsTrue();
        await Assert.That(IsFalse(await EvalIf(300L, "is", "byte"))).IsTrue();
    }

    // a file is json by its extension before it is read, and its content still is once it has been
    [Test] public async Task Is_AFilesKind_BeforeAndAfterItIsRead()
    {
        var ctx = _app.actor.list.User.Context;
        System.IO.Directory.CreateDirectory(_app.filesystem.root.Absolute);
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(_app.filesystem.root.Absolute, "c.json"), "{\"a\":1}");
        var file = new global::app.type.item.file.@this(global::app.type.item.path.@this.Resolve("/c.json", ctx), ctx);

        await Assert.That(IsTrue(await EvalIf(file, "is", "json"))).IsTrue();
        await Assert.That(IsFalse(await EvalIf(file, "is", "csv"))).IsTrue();

        var read = ctx.Ok(file);
        await read.Value();
        await Assert.That(read.Type.Name).IsNotEqualTo("file");
        await Assert.That(await read.Is("json", ctx)).IsTrue();
    }

    [Test] public async Task Is_AnArchivesKind()
    {
        var gzip = (global::app.module.archive.type.archive.kind.@this)_app.type.list["archive"].kind["gzip"]!;
        var ctx = _app.actor.list.User.Context;
        var archive = new global::app.module.archive.type.archive.@this([1, 2], new global::app.module.archive.type.archive.held.@this(_app.type.list[typeof(global::app.module.archive.type.archive.held.@this)], "file"),
            ctx.App.type.list[new global::app.type.@this("archive", gzip.Name), ctx]);
        await Assert.That(IsTrue(await EvalIf(archive, "is", "gzip"))).IsTrue();
    }

    // goal names a type and a kind of text: the type wins, so a text of kind goal is no goal
    [Test] public async Task Is_AWordThatNamesATypeAndAKind_AsksTheType()
    {
        var goalText = new global::app.type.item.text.@this("Start\n- write out 'hi'", new global::app.type.@this("text", typeof(global::app.type.item.text.@this), "goal"));
        await Assert.That(await goalText.Is("goal", _app.actor.list.User.Context)).IsFalse();
        await Assert.That(IsFalse(await EvalIf(goalText, "is", "goal"))).IsTrue();
    }

    // --- `if %path% exists` — path answers its own truthiness ---
    //
    // Before the fix, file.exists returned the path object and `if X exists`
    // compared a non-null object `== true` → always true. Now the path is
    // IBooleanResolvable and AsBooleanAsync() probes the filesystem, so the
    // condition reflects actual existence.

    // The paths sit under the evaluating caller's app root — in-root, so
    // AsBooleanAsync's gate auto-grants for the caller's actor.
    [Test] public async Task IfExists_PathToExistingFile_IsTrue()
    {
        // In the evaluating caller's root — the caller's actor is the one the existence probe asks for.
        System.IO.Directory.CreateDirectory(_app.filesystem.root.Absolute);
        var file = System.IO.Path.Combine(_app.filesystem.root.Absolute, "present-" + System.Guid.NewGuid().ToString("N")[..6] + ".txt");
        System.IO.File.WriteAllText(file, "x");
        var fp = _app.actor.list.User.Context.File(file);
        await Assert.That(IsTrue(await EvalIf(fp, "==", true))).IsTrue();
        System.IO.File.Delete(file);
    }

    [Test] public async Task IfExists_PathToMissingFile_IsFalse()
    {
        var missing = System.IO.Path.Combine(_app.filesystem.root.Absolute, "not-here.txt");
        var fp = _app.actor.list.User.Context.File(missing);
        await Assert.That(IsFalse(await EvalIf(fp, "==", true))).IsTrue();
    }

    // --- `if %x%` alone — no Operator: Left's own truth ---

    private Task<global::app.data.@this<global::app.type.item.@bool.@this>> Truth(object? left)
        => _eval.Evaluate(new If(_app.actor.list.User.Context) { Left = D(left) });

    [Test] public async Task BareIf_TrueBool_IsTrue() => await Assert.That(IsTrue(await Truth(true))).IsTrue();
    [Test] public async Task BareIf_FalseBool_IsFalse() => await Assert.That(IsFalse(await Truth(false))).IsTrue();

    [Test] public async Task BareIf_ExistingPath_IsTrue()
    {
        System.IO.Directory.CreateDirectory(_app.filesystem.root.Absolute);
        var file = System.IO.Path.Combine(_app.filesystem.root.Absolute, "present-" + System.Guid.NewGuid().ToString("N")[..6] + ".txt");
        System.IO.File.WriteAllText(file, "x");
        await Assert.That(IsTrue(await Truth(_app.actor.list.User.Context.File(file)))).IsTrue();
        System.IO.File.Delete(file);
    }

    [Test] public async Task BareIf_MissingPath_IsFalse()
        => await Assert.That(IsFalse(await Truth(_app.actor.list.User.Context.File(
            System.IO.Path.Combine(_app.filesystem.root.Absolute, "not-here.txt"))))).IsTrue();

    // --- Operands, judged at build ---

    private global::app.data.@this<global::app.type.item.choice.@this<Operator>> Op(string op)
        => _app.actor.list.User.Context.Ok<global::app.type.item.choice.@this<Operator>>((global::app.type.item.choice.@this<Operator>)new Operator(op));

    [Test] public async Task Operands_AComparisonWithoutRight_IsRefused()
        => await Assert.That((await _eval.Operands(Op("=="), null))?.Key).IsEqualTo("OperandMissing");

    [Test] public async Task Operands_EmptinessWithRight_IsRefused()
        => await Assert.That((await _eval.Operands(Op("isempty"), D(1)))?.Key).IsEqualTo("OperandExtra");

    [Test] public async Task Operands_RightWithoutOperator_IsRefused()
        => await Assert.That((await _eval.Operands(null, D(1)))?.Key).IsEqualTo("OperandExtra");

    [Test] public async Task Operands_RightNullWritten_IsARight()
        => await Assert.That(await _eval.Operands(Op("=="), _app.actor.list.User.Context.Ok((object?)null))).IsNull();

    [Test] public async Task Operands_LeftAlone_IsLeftsTruth()
        => await Assert.That(await _eval.Operands(null, null)).IsNull();
}
