using app.error;
using Operator = global::app.data.Operator;

namespace PLang.Tests.App.actions.assert;

/// <summary>
/// One assert: <c>assert.compare(Left, Operator, Right, Message)</c>, with the operators <c>if</c> has, so the two can't
/// answer differently.
/// </summary>
public class CompareTests
{
    private static global::app.@this App() => global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
        "plang-compare-" + System.Guid.NewGuid().ToString("N")[..8])).Testing();

    // Each operator with operands it holds of and operands it doesn't, as formal's properties; an operator asked of
    // Left alone has no Right.
    private static readonly (string Operator, string Left, string? Right, bool Holds)[] Rows =
    [
        ("==", "5", "5", true), ("==", "5", "6", false),
        ("==", "5", "5.0", true), ("==", "\"hello\"", "\"hello\"", true), ("==", "false", "false", true),
        ("==", "null", "null", true), ("==", "null", "5", false),
        ("isempty", "null", null, true), ("isempty", "\"hello\"", null, false),
        ("isnotempty", "\"hello\"", null, true), ("isnotempty", "null", null, false),
        // Left holds Right, never the other way round
        ("contains", "2", "[1, 2]", false), ("contains", "null", "\"x\"", false),
        ("<", "10", "5", false), (">", "3", "5", false),
        ("!=", "5", "6", true), ("!=", "5", "5", false),
        (">", "6", "5", true), (">", "5", "5", false),
        ("<", "4", "5", true), ("<", "5", "5", false),
        (">=", "5", "5", true), (">=", "-1", "0", false),
        ("<=", "5", "5", true), ("<=", "6", "5", false),
        ("contains", "[1, 2]", "2", true), ("contains", "\"abc\"", "\"z\"", false),
        ("notcontains", "\"abc\"", "\"z\"", true), ("notcontains", "[1, 2]", "2", false),
        ("startswith", "\"Ada\"", "\"A\"", true), ("startswith", "\"Ada\"", "\"d\"", false),
        ("notstartswith", "\"Ada\"", "\"d\"", true), ("notstartswith", "\"Ada\"", "\"A\"", false),
        ("endswith", "\"Ada\"", "\"a\"", true), ("endswith", "\"Ada\"", "\"d\"", false),
        ("notendswith", "\"Ada\"", "\"d\"", true), ("notendswith", "\"Ada\"", "\"a\"", false),
        ("in", "2", "[1, 2]", true), ("in", "3", "[1, 2]", false),
        ("notin", "3", "[1, 2]", true), ("notin", "2", "[1, 2]", false),
        ("isempty", "\"\"", null, true), ("isempty", "0", null, false),
        ("isnotempty", "0", null, true), ("isnotempty", "[]", null, false),
        ("is", "5", "\"number\"", true), ("is", "\"abc\"", "\"number\"", false),
        ("isnot", "\"abc\"", "\"number\"", true), ("isnot", "5", "\"number\"", false),
        ("and", "true", "true", true), ("and", "true", "false", false),
        ("or", "false", "true", true), ("or", "false", "false", false),
    ];

    public static IEnumerable<int> Row() => Enumerable.Range(0, Rows.Length);

    [Test]
    [MethodDataSource(nameof(Row))]
    public async Task AnAssert_AnswersAsAnIfDoes(int row)
    {
        var (op, left, right, holds) = Rows[row];
        var properties = $"Left={left}, Operator=\"{op}\"" + (right == null ? "" : $", Right={right}");
        await using var app = App();
        var context = app.actor.list.User.Context;

        var asked = await (await context.Action($"condition.if({properties})")).Start(context);
        await asked.IsSuccess();
        await Assert.That((await asked.Value())?.ToString()).IsEqualTo(holds ? "true" : "false").Because(properties);

        var asserted = await (await context.Action($"assert.compare({properties})")).Start(context);
        if (holds) await asserted.IsSuccess();
        else
        {
            await asserted.IsFailure();
            await Assert.That(asserted.Error).IsTypeOf<AssertionError>().Because(properties);
        }
    }

    [Test]
    public async Task EveryOperator_HasARowThatHoldsAndOneThatDoesNot()
    {
        foreach (var op in Operator.Choices(null))
        {
            await Assert.That(Rows.Any(row => row.Operator == op && row.Holds)).IsTrue().Because(op);
            await Assert.That(Rows.Any(row => row.Operator == op && !row.Holds)).IsTrue().Because(op);
        }
    }

    // --- an assert with no variable on either side checks nothing, whatever it asks: the build refuses it ---

    [Test]
    [Arguments("assert.compare(Left=true)")]
    [Arguments("assert.compare(Left=\"x\", Operator=\"isempty\")")]
    [Arguments("assert.compare(Left=\"x\", Operator=\"isnotempty\")")]
    [Arguments("assert.compare(Left=true, Operator=\"==\", Right=true)")]
    [Arguments("assert.compare(Left=5, Operator=\"==\", Right=5)")]
    [Arguments("assert.compare(Left=10, Operator=\">\", Right=5)")]
    [Arguments("assert.compare(Left=\"abc\", Operator=\"contains\", Right=\"b\")")]
    public async Task AnAssertOfAValueWrittenInTheStep_IsRefusedByTheBuild(string formal)
    {
        await using var app = App();
        var context = app.actor.list.User.Context;

        var refused = await (await context.Action(formal)).Build(context);

        await Assert.That(refused).IsNotNull();
        await Assert.That(refused!.list.Select(cause => cause.Key)).Contains("AssertUnvarying");
    }

    [Test]
    [Arguments("assert.compare(Left=%x%)")]
    [Arguments("assert.compare(Left=%x%, Operator=\"isempty\")")]
    [Arguments("assert.compare(Left=%x%, Operator=\"==\", Right=5)")]
    [Arguments("assert.compare(Left=5, Operator=\"==\", Right=%x%)")]
    public async Task AnAssertOfAVariable_Builds(string formal)
    {
        await using var app = App();
        var context = app.actor.list.User.Context;

        var refused = await (await context.Action(formal)).Build(context);

        await Assert.That(refused).IsNull().Because(refused?.Message ?? "");
    }

    // --- an operand that can't be read, and one set to null ---

    // no assertion holds of a file that can't be read, whatever it asks: the read's error is the answer
    [Test]
    [Arguments("assert.compare(Left=%gone%)")]
    [Arguments("assert.compare(Left=%gone%, Operator=\"==\", Right=\"x\")")]
    [Arguments("assert.compare(Left=\"x\", Operator=\"!=\", Right=%gone%)")]
    [Arguments("assert.compare(Left=%gone%, Operator=\"isempty\")")]
    [Arguments("assert.compare(Left=\"abc\", Operator=\"notcontains\", Right=%gone%)")]
    [Arguments("assert.compare(Left=%gone%, Operator=\">\", Right=1)")]
    public async Task AnOperandThatCantBeRead_IsTheAnswer(string formal)
    {
        await using var app = App();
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
    [Arguments("assert.compare(Left=%nothing%, Operator=\"isempty\")")]
    [Arguments("assert.compare(Left=%nothing%, Operator=\"==\", Right=false)")]
    [Arguments("assert.compare(Left=%nothing%, Operator=\"!=\", Right=\"x\")")]
    [Arguments("assert.compare(Left=%nothing%, Operator=\"notcontains\", Right=\"x\")")]
    public async Task AVariableSetToNull_IsNull(string formal)
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("nothing", new Data("nothing", (object?)null, context: context));

        await (await (await context.Action(formal)).Start(context)).IsSuccess();
    }

    // --- a value on its own is asked for its truth ---

    [Test]
    [Arguments("true", true)]
    [Arguments("false", false)]
    [Arguments("42", true)]
    [Arguments("0", false)]
    [Arguments("null", false)]
    public async Task AValueAlone_IsItsTruth(string written, bool holds)
    {
        await using var app = App();
        var context = app.actor.list.User.Context;

        var result = await (await context.Action($"assert.compare(Left={written})")).Start(context);

        if (holds) await result.IsSuccess();
        else await Assert.That(result.Error).IsTypeOf<AssertionError>();
    }

    // a path's truth is whether what it names is there, on its own and against false
    [Test]
    [Arguments("assert.compare(Left=%there%)", true)]
    [Arguments("assert.compare(Left=%missing%)", false)]
    [Arguments("assert.compare(Left=%there%, Operator=\"==\", Right=false)", false)]
    [Arguments("assert.compare(Left=%missing%, Operator=\"==\", Right=false)", true)]
    public async Task APath_IsAskedWhetherItIsThere(string formal, bool holds)
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var there = global::app.type.item.path.@this.Resolve("/there.txt", context);
        await (await there.WriteText("x", context)).IsSuccess();
        await context.Variable.Set("there", there);
        await context.Variable.Set("missing", global::app.type.item.path.@this.Resolve("/missing.txt", context));

        var result = await (await context.Action(formal)).Start(context);

        if (holds) await result.IsSuccess();
        else await Assert.That(result.Error).IsTypeOf<AssertionError>();
    }

    // --- each operand is read once: what was judged is what a failure shows, and what a read costs is paid once ---

    // %two.random% is "" or "x", picked anew at every read: were it read again for the failure, one of the 60 would show
    // the value that holds
    [Test]
    [Arguments("Left=%two.random%", "Expected: true, Actual: \"\"")]
    [Arguments("Left=%two.random%, Operator=\"==\", Right=\"x\"", "Expected: == \"x\", Actual: \"\"")]
    [Arguments("Left=\"x\", Operator=\"==\", Right=%two.random%", "Expected: == \"\", Actual: \"x\"")]
    [Arguments("Left=%two.random%, Operator=\"!=\", Right=\"x\"", "Expected: != \"x\", Actual: \"x\"")]
    [Arguments("Left=%two.random%, Operator=\"isempty\"", "Expected: isempty, Actual: \"x\"")]
    [Arguments("Left=%two.random%, Operator=\"isnotempty\"", "Expected: isnotempty, Actual: \"\"")]
    [Arguments("Left=%two.random%, Operator=\"contains\", Right=\"x\"", "Expected: contains \"x\", Actual: \"\"")]
    [Arguments("Left=%two.random%, Operator=\"notcontains\", Right=\"x\"", "Expected: notcontains \"x\", Actual: \"x\"")]
    [Arguments("Left=%two.random%, Operator=\">\", Right=\"a\"", "Expected: > \"a\", Actual: \"\"")]
    public async Task AnOperand_IsReadOnce(string properties, string failure)
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await (await (await context.Action("variable.set(Name=%two%, Value=[\"\", \"x\"])")).Start(context)).IsSuccess();
        var failures = new List<string>();

        for (var run = 0; run < 60; run++)
            if ((await (await context.Action($"assert.compare({properties})")).Start(context)).Error is { } error)
                failures.Add(error.Message);

        await Assert.That(failures.Count).IsBetween(1, 59);
        await Assert.That(string.Join(" | ", failures.Distinct())).IsEqualTo(failure);
    }

    [Test]
    public async Task TheStepsMessage_IsTheErrorsUserMessage()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;

        var result = await (await context.Action("assert.compare(Left=1, Operator=\"==\", Right=2, Message=\"Sum check\")"))
            .Start(context);

        await Assert.That((result.Error as AssertionError)?.UserMessage).IsEqualTo("Sum check");
    }

    // --- one action for comparing ---

    [Test]
    public async Task TheAssertModule_HasCompare_AndNoneOfTheTen()
    {
        await using var app = App();
        var assert = app.Module("assert");

        await Assert.That(assert["compare"]).IsNotNull();
        foreach (var action in (string[])["equals", "notEquals", "greaterThan", "lessThan", "contains", "notContains",
                     "isTrue", "isFalse", "isNull", "isNotNull"])
            await Assert.That(assert[action]).IsNull().Because($"assert.{action}");
    }
}
