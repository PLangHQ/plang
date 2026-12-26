using app.type.item.variable;
using app.module.condition;
using Operator = global::app.data.Operator;

namespace PLang.Tests.App.Modules.condition;

public class OperatorTests : System.IAsyncDisposable
{
    private readonly string _root;
    private readonly global::app.@this _app;

    public OperatorTests()
    {
        _root = "/tmp/optests-" + System.Guid.NewGuid().ToString("N")[..6];
        _app = global::PLang.Tests.Parent.App(_root).Testing();
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        if (System.IO.Directory.Exists(_root)) System.IO.Directory.Delete(_root, true);
    }

    private Data D(object? value) => value == null ? new Data("", context: _app.actor.list.User.Context) : _app.actor.list.User.Context.Ok(value);

    // The operator's plang answer, read as its bool once it is known to be an answer, not an error.
    private async Task<bool> Is(Operator op, Data? left, Data? right)
    {
        var answer = await op.Evaluate(left, right, _app.actor.list.User.Context);
        await answer.IsSuccess();
        return answer.ToBoolean();
    }

    // --- Construction ---

    [Test]
    public async Task Constructor_ValidOperator_Succeeds()
    {
        var op = new Operator("==");
        await Assert.That(op.Value).IsEqualTo("==");
    }

    [Test]
    public async Task Constructor_CaseInsensitive()
    {
        var op = new Operator("CONTAINS");
        await Assert.That(op.Value).IsEqualTo("contains");
    }

    [Test]
    public async Task Constructor_InvalidOperator_Throws()
    {
        await Assert.That(() => new Operator("equals")).ThrowsException()
            .WithMessageMatching("*Unsupported operator*");
    }

    // --- Choices ---

    [Test]
    public async Task Choices_ContainsAllOperators()
    {
        var values = Operator.Choices(null);
        await Assert.That(values).Contains("==");
        await Assert.That(values).Contains("!=");
        await Assert.That(values).Contains(">");
        await Assert.That(values).Contains("<");
        await Assert.That(values).Contains(">=");
        await Assert.That(values).Contains("<=");
        await Assert.That(values).Contains("contains");
        await Assert.That(values).Contains("startswith");
        await Assert.That(values).Contains("endswith");
        await Assert.That(values).Contains("in");
        await Assert.That(values).Contains("isempty");
        await Assert.That(values).Contains("and");
        await Assert.That(values).Contains("or");
    }

    // --- Evaluate with Data ---

    [Test]
    public async Task Evaluate_Equals_SameInts()
    {
        var op = new Operator("==");
        await Assert.That(Is(op, D(5), D(5))).IsTrue();
    }

    [Test]
    public async Task Evaluate_Equals_DifferentInts()
    {
        var op = new Operator("==");
        await Assert.That(Is(op, D(5), D(10))).IsFalse();
    }

    [Test]
    public async Task Evaluate_Equals_True_WithBoolLeft()
    {
        var op = new Operator("==");
        await Assert.That(Is(op, D(true), D(true))).IsTrue();
        await Assert.That(Is(op, D(false), D(true))).IsFalse();
    }

    [Test]
    public async Task Evaluate_Equals_True_WithNonBoolLeft_ChecksIsInitialized()
    {
        var op = new Operator("==");
        // Non-bool value == true → checks IsInitialized
        await Assert.That(Is(op, D(42), D(true))).IsTrue();
        await Assert.That(Is(op, D("hello"), D(true))).IsTrue();
        // Null Data == true → not initialized
        await Assert.That(Is(op, null, D(true))).IsFalse();
        // Uninitialized Data == true → false
        await Assert.That(Is(op, new Data("", context: _app.actor.list.User.Context), D(true))).IsFalse();
    }

    [Test]
    public async Task Evaluate_Contains_CaseInsensitive()
    {
        var op = new Operator("contains");
        await Assert.That(Is(op, D("Hello World"), D("WORLD"))).IsTrue();
    }

    [Test]
    public async Task Evaluate_GreaterThan()
    {
        var op = new Operator(">");
        await Assert.That(Is(op, D(10), D(5))).IsTrue();
        await Assert.That(Is(op, D(5), D(10))).IsFalse();
    }

    // --- Implicit conversion ---

    [Test]
    public async Task ImplicitConversion_ToString()
    {
        Operator op = new Operator("==");
        string value = op;
        await Assert.That(value).IsEqualTo("==");
    }

    [Test]
    public async Task ImplicitConversion_FromString()
    {
        Operator op = "contains";
        await Assert.That(op.Value).IsEqualTo("contains");
    }

    [Test]
    public async Task ImplicitConversion_FromString_Invalid_Throws()
    {
        await Assert.That(() => { Operator op = "equals"; }).ThrowsException();
    }

    // --- Enum ↔ string normalization (Operator.NormalizeTypes) ---
    // Used by `where Status equals 'Timeout'` patterns: PLang side has a string,
    // C# side has an enum value. Without normalization, Enum.Equals("Timeout") is
    // always false and the filter silently matches nothing.

    [Test]
    public async Task Equal_EnumLeft_StringRight_NormalizesToEnumName()
    {
        var op = new Operator("==");
        var matches = await Is(op, D(global::app.test.Status.Timeout), D("Timeout"));
        await Assert.That(matches).IsTrue();
    }

    [Test]
    public async Task Equal_StringLeft_EnumRight_NormalizesToEnumName()
    {
        var op = new Operator("==");
        var matches = await Is(op, D("Fail"), D(global::app.test.Status.Fail));
        await Assert.That(matches).IsTrue();
    }

    // --- A side that can't be read ---

    // %gone%: a file read by name, gone before its content was
    private async Task<Data> Gone()
    {
        var context = _app.actor.list.User.Context;
        var path = global::app.type.item.path.@this.Resolve("/gone.txt", context);
        await (await path.WriteText("x", context)).IsSuccess();
        await context.Variable.Set("gone", await path.Read(context));
        await (await path.Delete(context)).IsSuccess();
        return (await context.Action("variable.set(Name=%y%, Value=%gone%)"))["Value"]!.Data(context);
    }

    // a text question of a file that can't be read has no answer: the read's error is it, on either side, asked or denied
    [Test]
    [Arguments("contains")]
    [Arguments("notcontains")]
    [Arguments("in")]
    [Arguments("notin")]
    [Arguments("startswith")]
    [Arguments("notstartswith")]
    [Arguments("endswith")]
    [Arguments("notendswith")]
    public async Task ASideThatCantBeRead_IsTheAnswer(string op)
    {
        var context = _app.actor.list.User.Context;
        foreach (var answer in new[]
                 {
                     await new Operator(op).Evaluate(await Gone(), D("x"), context),
                     await new Operator(op).Evaluate(D("x"), await Gone(), context),
                 })
        {
            await answer.IsFailure();
            await Assert.That(answer.Error!.Message).Contains("gone.txt");
        }
    }

    // a field a schema has and that wasn't sent holds nothing: it contains, starts with and ends with nothing, with no
    // error. A variable never set can't reach an operator from a step (it stops first); this field can.
    [Test]
    [Arguments("contains", false)]
    [Arguments("notcontains", true)]
    [Arguments("in", false)]
    [Arguments("notin", true)]
    [Arguments("startswith", false)]
    [Arguments("notstartswith", true)]
    [Arguments("endswith", false)]
    [Arguments("notendswith", true)]
    public async Task AVariableThatIsntSet_HoldsNothing(string op, bool expected)
    {
        var context = _app.actor.list.User.Context;
        System.IO.Directory.CreateDirectory(_root);
        System.IO.File.WriteAllText(System.IO.Path.Combine(_root, "user.schema.json"),
            """{ "type": "object", "properties": { "name": { "type": "string" }, "phone": { "type": "string" } } }""");
        var made = await (await context.Action("variable.set(Name=%form%, Value={\"name\": \"a\"}, Type=\"user.schema.json\")")).Start(context);
        await made.IsSuccess();
        async Task<Data> Unset() => (await context.Action("variable.set(Name=%y%, Value=%form.phone%)"))["Value"]!.Data(context);

        // the letters of "null" too: nothing is no word
        foreach (var letters in new[] { "a", "null" })
        {
            await Assert.That(await Is(new Operator(op), await Unset(), D(letters))).IsEqualTo(expected);
            await Assert.That(await Is(new Operator(op), D(letters), await Unset())).IsEqualTo(expected);
        }
    }

    [Test]
    public async Task Equal_EnumVsMismatchedString_DoesNotMatch()
    {
        var op = new Operator("==");
        var matches = await Is(op, D(global::app.test.Status.Pass), D("Fail"));
        await Assert.That(matches).IsFalse();
    }
}
