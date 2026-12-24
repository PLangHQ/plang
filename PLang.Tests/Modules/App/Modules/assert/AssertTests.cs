using app.actor.context;
using app;
using app.error;
using app.type.item.variable;
using AssertEquals = global::app.module.assert.Equals;
using AssertNotEquals = global::app.module.assert.NotEquals;
using AssertIsTrue = global::app.module.assert.IsTrue;
using AssertIsFalse = global::app.module.assert.IsFalse;
using AssertIsNull = global::app.module.assert.IsNull;
using AssertIsNotNull = global::app.module.assert.IsNotNull;
using AssertContains = global::app.module.assert.Contains;
using AssertGreaterThan = global::app.module.assert.GreaterThan;
using AssertLessThan = global::app.module.assert.LessThan;

namespace PLang.Tests.App.actions.assert;

public class AssertTests
{
    private (global::app.actor.context.@this context, Variables memory) CreateContext()
    {
        var app = global::PLang.Tests.Parent.App("/app").Testing();
        return (app.actor.list.User.Context, app.actor.list.User.Context.Variable);
    }

    private static Data D(global::app.actor.context.@this ctx, object? value) => value == null ? new Data("", context: ctx) : ctx.Ok(value);

    // --- An operand that can't be read ---

    // no assertion holds of a file that can't be read, whatever it asks: the read's error is the answer
    [Test]
    [Arguments("assert.equals(Expected=\"x\", Actual=%gone%)")]
    [Arguments("assert.equals(Expected=%gone%, Actual=\"x\")")]
    [Arguments("assert.equals(Expected=%gone%, Actual=%gone%)")]
    [Arguments("assert.notEquals(Expected=\"x\", Actual=%gone%)")]
    [Arguments("assert.notEquals(Expected=%gone%, Actual=\"x\")")]
    [Arguments("assert.isTrue(Value=%gone%)")]
    [Arguments("assert.isFalse(Value=%gone%)")]
    [Arguments("assert.isNull(Value=%gone%)")]
    [Arguments("assert.isNotNull(Value=%gone%)")]
    [Arguments("assert.contains(Container=%gone%, Value=\"x\")")]
    [Arguments("assert.contains(Container=\"abc\", Value=%gone%)")]
    [Arguments("assert.notContains(Container=%gone%, Value=\"x\")")]
    [Arguments("assert.notContains(Container=\"abc\", Value=%gone%)")]
    [Arguments("assert.greaterThan(A=%gone%, B=1)")]
    [Arguments("assert.greaterThan(A=1, B=%gone%)")]
    [Arguments("assert.lessThan(A=%gone%, B=1)")]
    [Arguments("assert.lessThan(A=1, B=%gone%)")]
    public async Task AnOperandThatCantBeRead_IsTheAnswer(string formal)
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-assert-" + System.Guid.NewGuid().ToString("N")[..8])).Testing();
        var context = app.actor.list.User.Context;
        var path = global::app.type.item.path.@this.Resolve("/gone.txt", context);
        await (await path.WriteText("x", context)).IsSuccess();
        await context.Variable.Set("gone", await path.Read(context));
        await (await path.Delete(context)).IsSuccess();

        var result = await (await context.Action(formal)).Start(context);

        await result.IsFailure();
        await Assert.That(result.Error).IsNotTypeOf<AssertionError>();
        await Assert.That(result.Error!.Message).Contains("gone.txt");
    }

    // a variable set to null is null, and asking so is no error (one never set stops: NeverSetQuestionTests)
    [Test]
    [Arguments("assert.isNull(Value=%nothing%)")]
    [Arguments("assert.isFalse(Value=%nothing%)")]
    [Arguments("assert.notEquals(Expected=\"x\", Actual=%nothing%)")]
    [Arguments("assert.notContains(Container=%nothing%, Value=\"x\")")]
    public async Task AVariableSetToNull_IsNull(string formal)
    {
        var (context, memory) = CreateContext();
        await memory.Set("nothing", new Data("nothing", (object?)null, context: context));

        await (await (await context.Action(formal)).Start(context)).IsSuccess();
    }

    // each operand is read once, whether the assertion holds or fails: what was judged is what a failure shows, and what
    // a read costs is paid once
    [Test]
    [Arguments("assert.equals(Expected=\"x\", Actual=%read%)")]
    [Arguments("assert.equals(Expected=\"y\", Actual=%read%)")]
    [Arguments("assert.notEquals(Expected=\"x\", Actual=%read%)")]
    [Arguments("assert.isTrue(Value=%read%)")]
    [Arguments("assert.isFalse(Value=%read%)")]
    [Arguments("assert.isNull(Value=%read%)")]
    [Arguments("assert.isNotNull(Value=%read%)")]
    [Arguments("assert.contains(Container=%read%, Value=\"x\")")]
    [Arguments("assert.contains(Container=%read%, Value=\"y\")")]
    [Arguments("assert.notContains(Container=%read%, Value=\"x\")")]
    [Arguments("assert.greaterThan(A=%read%, B=\"y\")")]
    [Arguments("assert.lessThan(A=%read%, B=\"y\")")]
    public async Task AnOperand_IsReadOnce(string formal)
    {
        var (context, memory) = CreateContext();
        var reads = 0;
        await memory.Set(new global::app.data.DynamicData("read", asker => { reads++; return asker.Ok("x"); }, context));
        var operand = (await context.Action(formal)).Property.Single(option => option.Data(context).IsVariable).Data(context);
        reads = 0;
        await operand.Held();
        var once = reads;
        var action = await context.Action(formal);
        reads = 0;

        await action.Start(context);

        await Assert.That(once).IsGreaterThan(0);
        await Assert.That(reads).IsEqualTo(once);
    }

    // --- A failure shows each operand's value ---

    // `assert %n% equals 8` with %n% = 7: the failure says 7, never the %n% the step wrote
    [Test]
    public async Task Equals_Failing_NamesTheValue_NotTheVariable()
    {
        var (context, memory) = CreateContext();
        await memory.Set("n", 7L);

        var result = await Make.Action(context, "assert", "equals", ("Expected", 8L), ("Actual", "%n%")).Start(context);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("Actual: 7");
        await Assert.That(result.Error!.Message).DoesNotContain("%n%");
    }

    // a sensitive value in a failure is shown masked — its characters never reach the message
    [Test]
    public async Task NotEquals_Failing_ShowsASensitiveValueMasked()
    {
        var (context, memory) = CreateContext();
        await memory.Set(new Data("pw", new global::app.type.item.sensitive.@this("hunter2", context.App.type.list[typeof(global::app.type.item.sensitive.@this)]), context: context));

        var result = await Make.Action(context, "assert", "notEquals", ("Expected", "%pw%"), ("Actual", "%pw%")).Start(context);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("****");
        await Assert.That(result.Error!.Message).DoesNotContain("hunter2");
        await Assert.That(result.Error!.Message).DoesNotContain("%pw%");
    }

    // --- Equals ---

    [Test]
    public async Task Equals_SameInts_Passes()
    {
        var (context, _) = CreateContext();
        var action = new AssertEquals(context) { Expected = D(context, 42), Actual = D(context, 42) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task Equals_DifferentValues_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertEquals(context) { Expected = D(context, 42), Actual = D(context, 99) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error is AssertionError).IsTrue();
    }

    [Test]
    public async Task Equals_IntAndDouble_CoercesAndPasses()
    {
        var (context, _) = CreateContext();
        var action = new AssertEquals(context) { Expected = D(context, 5), Actual = D(context, 5.0) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task Equals_Strings_Passes()
    {
        var (context, _) = CreateContext();
        var action = new AssertEquals(context) { Expected = D(context, "hello"), Actual = D(context, "hello") };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task Equals_NullBothSides_Passes()
    {
        var (context, _) = CreateContext();
        var action = new AssertEquals(context) { Expected = D(context, null), Actual = D(context, null) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task Equals_NullVsValue_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertEquals(context) { Expected = D(context, null), Actual = D(context, 5) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    [Test]
    public async Task Equals_CustomMessage_IncludedInError()
    {
        var (context, _) = CreateContext();
        var action = new AssertEquals(context) { Expected = D(context, 1), Actual = D(context, 2), Message = (global::app.type.item.text.@this)"Sum check" };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
        var error = result.Error as AssertionError;
        await Assert.That(error).IsNotNull();
        await Assert.That(error!.UserMessage).IsEqualTo("Sum check");
    }

    // --- NotEquals ---

    [Test]
    public async Task NotEquals_DifferentValues_Passes()
    {
        var (context, _) = CreateContext();
        var action = new AssertNotEquals(context) { Expected = D(context, 1), Actual = D(context, 2) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task NotEquals_SameValues_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertNotEquals(context) { Expected = D(context, 5), Actual = D(context, 5) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    // --- IsTrue ---

    [Test]
    public async Task IsTrue_TrueValue_Passes()
    {
        var (context, _) = CreateContext();
        var action = new AssertIsTrue(context) { Value = D(context, true) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task IsTrue_FalseValue_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertIsTrue(context) { Value = D(context, false) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    [Test]
    public async Task IsTrue_NonZeroNumber_Passes()
    {
        var (context, _) = CreateContext();
        var action = new AssertIsTrue(context) { Value = D(context, 42) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task IsTrue_Zero_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertIsTrue(context) { Value = D(context, 0) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    [Test]
    public async Task IsTrue_Null_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertIsTrue(context) { Value = D(context, null) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    // --- IsFalse ---

    [Test]
    public async Task IsFalse_FalseValue_Passes()
    {
        var (context, _) = CreateContext();
        var action = new AssertIsFalse(context) { Value = D(context, false) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task IsFalse_TrueValue_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertIsFalse(context) { Value = D(context, true) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    [Test]
    public async Task IsFalse_Null_Passes()
    {
        var (context, _) = CreateContext();
        var action = new AssertIsFalse(context) { Value = D(context, null) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    // --- IsTrue/IsFalse over a path ---
    //
    // ResolveTruthy must route an IBooleanResolvable value (a path) through
    // Data.ToBooleanAsync — not fall to IsTruthy, whose `return true`
    // catch-all for any non-null object is the always-true bug class.
    // Deleting the IBooleanResolvable branch in ResolveTruthy flips both
    // Missing_Fails / Existing_Passes red — they're the regression guard.

    private static (global::app.@this app, string root) MakeAppRoot(string tag)
    {
        var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-assertpath-" + tag + "-" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(root);
        return (global::PLang.Tests.Parent.App(root).Testing(), root);
    }

    [Test]
    public async Task IsTrue_PathToExistingFile_Passes()
    {
        var (app, root) = MakeAppRoot("istrue-yes");
        var filePath = System.IO.Path.Combine(root, "exists.txt");
        System.IO.File.WriteAllText(filePath, "x");
        var fp = app.actor.list.User.Context.File(filePath);
        var action = new AssertIsTrue(app.actor.list.User.Context) { Value = D(app.actor.list.User.Context, fp) };
        await action.Attach(null, app.actor.list.User.Context);
        var result = await action.Start();
        await result.IsSuccess();
        System.IO.Directory.Delete(root, true);
    }

    [Test]
    public async Task IsTrue_PathToMissingFile_Fails()
    {
        var (app, root) = MakeAppRoot("istrue-no");
        var missing = System.IO.Path.Combine(root, "nope.txt");
        var fp = app.actor.list.User.Context.File(missing);
        var action = new AssertIsTrue(app.actor.list.User.Context) { Value = D(app.actor.list.User.Context, fp) };
        await action.Attach(null, app.actor.list.User.Context);
        var result = await action.Start();
        await result.IsFailure();
        await Assert.That(result.Error is AssertionError).IsTrue();
        System.IO.Directory.Delete(root, true);
    }

    [Test]
    public async Task IsFalse_PathToMissingFile_Passes()
    {
        var (app, root) = MakeAppRoot("isfalse-yes");
        var missing = System.IO.Path.Combine(root, "still-nope.txt");
        var fp = app.actor.list.User.Context.File(missing);
        var action = new AssertIsFalse(app.actor.list.User.Context) { Value = D(app.actor.list.User.Context, fp) };
        await action.Attach(null, app.actor.list.User.Context);
        var result = await action.Start();
        await result.IsSuccess();
        System.IO.Directory.Delete(root, true);
    }

    [Test]
    public async Task IsFalse_PathToExistingFile_Fails()
    {
        var (app, root) = MakeAppRoot("isfalse-no");
        var filePath = System.IO.Path.Combine(root, "really-here.txt");
        System.IO.File.WriteAllText(filePath, "x");
        var fp = app.actor.list.User.Context.File(filePath);
        var action = new AssertIsFalse(app.actor.list.User.Context) { Value = D(app.actor.list.User.Context, fp) };
        await action.Attach(null, app.actor.list.User.Context);
        var result = await action.Start();
        await result.IsFailure();
        await Assert.That(result.Error is AssertionError).IsTrue();
        System.IO.Directory.Delete(root, true);
    }

    // --- IsNull ---

    [Test]
    public async Task IsNull_NullValue_Passes()
    {
        var (context, _) = CreateContext();
        var action = new AssertIsNull(context) { Value = D(context, null) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task IsNull_NonNullValue_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertIsNull(context) { Value = D(context, "hello") };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    // --- IsNotNull ---

    [Test]
    public async Task IsNotNull_NonNullValue_Passes()
    {
        var (context, _) = CreateContext();
        var action = new AssertIsNotNull(context) { Value = D(context, "hello") };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task IsNotNull_NullValue_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertIsNotNull(context) { Value = D(context, null) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    // --- Contains ---

    [Test]
    public async Task Contains_StringContainsSubstring_Passes()
    {
        var (context, _) = CreateContext();
        var action = new AssertContains(context) { Value = D(context, "hello world"), Container = D(context, "world") };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task Contains_StringDoesNotContain_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertContains(context) { Value = D(context, "hello world"), Container = D(context, "xyz") };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    [Test]
    public async Task Contains_ListContainsElement_Passes()
    {
        var (context, _) = CreateContext();
        var list = new List<object> { 1, 2, 3 };
        var action = new AssertContains(context) { Value = D(context, list), Container = D(context, 2) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task Contains_ListDoesNotContain_Fails()
    {
        var (context, _) = CreateContext();
        var list = new List<object> { 1, 2, 3 };
        var action = new AssertContains(context) { Value = D(context, list), Container = D(context, 99) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    [Test]
    public async Task Contains_NullValue_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertContains(context) { Value = D(context, null), Container = D(context, "x") };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    // --- GreaterThan ---

    [Test]
    public async Task GreaterThan_LargerValue_Passes()
    {
        var (context, _) = CreateContext();
        var action = new AssertGreaterThan(context) { A = D(context, 10), B = D(context, 5) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task GreaterThan_EqualValues_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertGreaterThan(context) { A = D(context, 5), B = D(context, 5) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    [Test]
    public async Task GreaterThan_SmallerValue_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertGreaterThan(context) { A = D(context, 3), B = D(context, 5) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    // --- LessThan ---

    [Test]
    public async Task LessThan_SmallerValue_Passes()
    {
        var (context, _) = CreateContext();
        var action = new AssertLessThan(context) { A = D(context, 3), B = D(context, 5) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsSuccess();
    }

    [Test]
    public async Task LessThan_EqualValues_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertLessThan(context) { A = D(context, 5), B = D(context, 5) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }

    [Test]
    public async Task LessThan_LargerValue_Fails()
    {
        var (context, _) = CreateContext();
        var action = new AssertLessThan(context) { A = D(context, 10), B = D(context, 5) };
        await action.Attach(null, context);
        var result = await action.Start();
        await result.IsFailure();
    }
}
