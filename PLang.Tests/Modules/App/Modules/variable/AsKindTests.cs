namespace PLang.Tests.App.Modules.variable;

/// <summary><c>as</c> gives the kind it names, whatever the value was before, or an error that says why it can't. A
/// number written in the step is made from the characters the step wrote, never from the double they read as.</summary>
public class AsKindTests : NeverSetFixture
{
    private const string Decimal = "{name: \"number\", kind: \"decimal\"}";
    private const string Int = "{name: \"number\", kind: \"int\"}";
    private const string Every = "12345678901234567.89";
    private const string TooLarge = "100000000000000000000000000000000000000000.5";

    private static string As(string name, string value, string type) => $"variable.set(Name=%{name}%, Value={value}, Type={type})";

    // The .pr of a goal of these steps as a build writes it, `literal` in the place of 777.25: the number's own characters,
    // which formal would have read as a double first.
    private async Task<string> Pr(string literal, params string[] steps)
    {
        var goal = await Goal("Written", steps);
        var pr = await Ctx.Pr(goal);
        await Assert.That(pr).Contains("777.25");
        return pr.Replace("777.25", literal);
    }

    private async Task<global::app.goal.@this> Read(global::app.@this app, string pr)
        => await global::PLang.Tests.Shared.RealGoalLoad.Read(app, pr,
            global::app.type.item.path.@this.Resolve("/.build/written.pr", app.actor.list.User.Context));

    private static async Task<(string? kind, string? written)> Number(global::app.actor.context.@this context, string name)
    {
        var value = await (await context.Variable.Get(name)).Value();
        var number = value as global::app.type.item.number.@this;
        return (number?.Kind.Name, number?.ToString());
    }

    // every error in the answer: itself and its causes
    private static IEnumerable<global::app.error.@this> All(global::app.error.@this error)
        => error.list.SelectMany(All).Prepend(error);

    // ── 8: the same characters, each run ──

    [Test]
    public async Task ADecimalWrittenInAStep_IsOneEachRun_InOneRunAndInTwo()
    {
        var pr = await Pr("3.10", As("price", "777.25", Decimal));

        var goal = await Read(App, pr);
        for (var run = 0; run < 2; run++)
        {
            await (await goal.Start(Ctx)).IsSuccess();
            await Assert.That(await Number(Ctx, "price")).IsEqualTo(("decimal", "3.10"));
        }

        await using var again = global::PLang.Tests.Parent.App(Dir).Testing();
        var context = again.actor.list.User.Context;
        await (await (await Read(again, pr)).Start(context)).IsSuccess();
        await Assert.That(await Number(context, "price")).IsEqualTo(("decimal", "3.10"));
    }

    [Test]
    public async Task ADecimalWrittenInAStep_KeepsEveryDigit()
    {
        var goal = await Read(App, await Pr(Every, As("total", "777.25", Decimal)));

        await (await goal.Start(Ctx)).IsSuccess();

        await Assert.That(await Number(Ctx, "total")).IsEqualTo(("decimal", Every));
    }

    // ── 10b: from a variable, whoever opened it first ──

    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task AVariablesNumber_IsMadeOfWhatTheStepWrote_OpenedOrNot(bool isOpened, bool isCopied)
    {
        var from = isCopied ? "%copy%" : "%raw%";
        string[] steps =
        [
            "variable.set(Name=%raw%, Value=777.25)",
            .. isCopied ? ["variable.set(Name=%copy%, Value=%raw%)"] : System.Array.Empty<string>(),
            .. isOpened ? [$"condition.if(Left={from}) {{ variable.set(Name=%seen%, Value=1) }}"] : System.Array.Empty<string>(),
            As("total", from, Decimal),
        ];
        var goal = await Read(App, await Pr(Every, steps));

        await (await goal.Start(Ctx)).IsSuccess();

        await Assert.That(await Number(Ctx, "total")).IsEqualTo(("decimal", Every));
        await Assert.That((await Number(Ctx, "raw")).kind).IsEqualTo("double");
    }

    [Test] // the number is one decimal, whoever asks it for one
    public async Task ADoubleWrittenInAStep_GivesEveryDigit_InACalculationAsInAs()
    {
        var goal = await Read(App, await Pr(Every, "variable.set(Name=%raw%, Value=777.25)"));
        await (await goal.Start(Ctx)).IsSuccess();
        await (await Run(As("one", "1", Decimal), "math.multiply(A=%raw%, B=%one%); variable.set(Name=%total%, Value=%!data%)")).IsSuccess();

        await Assert.That(await Number(Ctx, "raw")).IsNotEqualTo(("double", Every));
        await Assert.That(await Number(Ctx, "total")).IsEqualTo(("decimal", Every));
        var raw = (await (await Ctx.Variable.Get("raw")).Value())!;
        await Assert.That(raw.Clr<decimal?>()).IsEqualTo(12345678901234567.89m);
    }

    // ── 9: what doesn't fit the kind ──

    [Test]
    [Arguments(TooLarge, Decimal, null)]
    [Arguments("3.5", Int, "FractionalToInteger")]
    [Arguments("-5", "{name: \"number\", kind: \"uint\"}", "NumberOutOfRange")]
    public async Task ALiteralThatDoesntFitTheKind_IsRefusedAtBuild(string literal, string type, string? key)
    {
        var goal = await Read(App, await Pr(literal, As("n", "777.25", type)));

        var error = await goal.Validate(Ctx);

        await Assert.That(error).IsNotNull();
        var keys = All(error!).Select(one => one.Key).ToList();
        await Assert.That(keys).DoesNotContain("ServiceError");
        if (key != null) await Assert.That(keys).Contains(key);
        // plang's words, never .NET's
        await Assert.That(string.Join(" ", All(error!).Select(one => one.Message))).DoesNotContain("Value was either");
    }

    [Test]
    [Arguments(TooLarge, Decimal, null)]
    [Arguments("3.5", Int, "FractionalToInteger")]
    [Arguments("-5", "{name: \"number\", kind: \"uint\"}", "NumberOutOfRange")]
    public async Task AVariableThatDoesntFitTheKind_StopsTheStep_AndSetsNothing(string held, string type, string? key)
    {
        var result = await Run($"variable.set(Name=%from%, Value={held})", As("n", "%from%", type));

        await Assert.That(result.Success).IsFalse().Because("the value doesn't fit the kind");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        if (key != null) await Assert.That(result.Error.Key).IsEqualTo(key);
        await Assert.That(result.Error.Message).DoesNotContain("Value was either");
        await Assert.That(await IsSet("n")).IsFalse();
    }

    // ── 10: a schema's field declared decimal ──

    private const string Order = "{name: \"dict\", schema: {amount: {name: \"number\", kind: \"decimal\"}}}";

    [Test]
    public async Task ASchemasDecimalField_GivenJson_IsADecimalOfTheSameValue()
    {
        // json makes a double of its number at once, so it is exact up to 15 digits
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "order.json"), "{\"amount\": 12345678901.25}");

        var result = await Run("file.read(Path=\"order.json\"); variable.set(Name=%request%, Value=%!data%)",
            As("order", "%request%", Order), "variable.set(Name=%amount%, Value=%order.amount%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Number(Ctx, "amount")).IsEqualTo(("decimal", "12345678901.25"));
    }

    [Test]
    public async Task ASchemasDecimalField_GivenAVariableThatHoldsADouble_IsADecimal()
    {
        var result = await Run("variable.set(Name=%double%, Value=3.5)",
            As("order", "{\"amount\": %double%}", Order), "variable.set(Name=%amount%, Value=%order.amount%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Number(Ctx, "amount")).IsEqualTo(("decimal", "3.5"));
    }

    // ── 11: each type that has kinds: a value of one kind declared another ──
    // What each class's own Create makes of it: number builds it by the kind; text, binary and base64 are born again
    // holding the declaration; duration and size hand it to the standard asked for.

    private const string Gif = "R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7";

    public static IEnumerable<(string value, string type, string from, string to)> Kinds()
    {
        // from a text, so the value is of its first kind whatever a number written in a step does
        yield return ("\"5\"", "number", "int", "decimal");
        yield return ("\"5\"", "number", "decimal", "long");
        yield return ("\"# made up\"", "text", "md", "html");
        yield return ("\"bWFkZSB1cA==\"", "binary", "gif", "pdf");
        yield return ("\"made up\"", "base64", "gif", "pdf");
        yield return ("\"PT30S\"", "duration", "iso", "short");
        yield return ("\"30s\"", "duration", "short", "iso");
        yield return ("\"100 MB\"", "size", "si", "iec");
        yield return ("\"100 MiB\"", "size", "iec", "si");
    }

    private static string Kind(string type, string kind) => $"{{name: \"{type}\", kind: \"{kind}\"}}";

    private async Task<global::app.data.@this> Held2(string value, string type, string from, string to)
    {
        var first = await Run(As("a", value, Kind(type, from)));
        await Assert.That(first.Success).IsTrue().Because($"the value of the first kind: {Why(first)}");
        await Assert.That((await Ctx.Variable.Get("a")).Type!.kind.Name).IsEqualTo(from);
        return await Run(As("b", "%a%", Kind(type, to)));
    }

    [Test]
    [MethodDataSource(nameof(Kinds))]
    public async Task AValueOfOneKind_DeclaredAnother_IsTheOther(string value, string type, string from, string to)
    {
        var result = await Held2(value, type, from, to);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        var made = await Ctx.Variable.Get("b");
        await Assert.That((await made.Value()).Type.kind.Name).IsEqualTo(to);
        // the value it was made from is as it was
        await Assert.That((await Ctx.Variable.Get("a")).Type!.kind.Name).IsEqualTo(from);
    }

    [Test] // a choice's kind is its set: one set's word is none of another's
    public async Task AChoiceOfOneSet_DeclaredAnother_IsRefused()
    {
        var result = await Held2("\"user\"", "choice", "actor", "operator");

        await Assert.That(result.Success).IsFalse().Because("a choice of actors is no operator");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        await Assert.That(await IsSet("b")).IsFalse();
    }

    private const string Digest = "9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08";

    [Test] // a digest by one algorithm is none by another, whether it is a hash already or still the text of one
    public async Task AHashByOneAlgorithm_DeclaredAnother_IsRefused()
    {
        const string value = "\"keccak256:" + Digest + "\"";
        var result = await Held2(value, "hash", "keccak256", "sha256");
        var text = await Run(As("c", value, Kind("hash", "sha256")));

        await Assert.That(result.Success).IsFalse().Because("a value of one kind is none of the other");
        await Assert.That(result.Error!.Key).IsEqualTo("TypeConversionFailed").Because(result.Error.Message);
        await Assert.That(await IsSet("b")).IsFalse();
        await Assert.That(text.Success).IsFalse().Because("nor is the text of one");
        await Assert.That(text.Error!.Key).IsEqualTo("TypeConversionFailed").Because(text.Error.Message);
    }

    [Test]
    public async Task ADigestDeclaredAKindThereIsNot_SaysSo()
    {
        var result = await Run(As("a", $"\"{Digest}\"", Kind("hash", "md5")));

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("HashInvalid").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("'md5' is no kind of hash");
        await Assert.That(result.Error.Message).Contains("sha256");
    }

    [Test]
    public async Task ADigestThatNamesNoAlgorithm_IsOfTheKindAskedFor()
    {
        var result = await Run(As("a", $"\"{Digest}\"", Kind("hash", "sha256")));

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        var hash = (await (await Ctx.Variable.Get("a")).Value()) as global::app.module.crypto.type.hash.@this;
        await Assert.That(hash!.Algorithm!.Name).IsEqualTo("sha256");
        await Assert.That(hash.Type.kind.Name).IsEqualTo("sha256");
    }

    // ── a list's rows: of the kind the list is declared, whatever kind it was a list of ──

    private static string ListOf(string? kind)
        => "{name: \"list\", kind: {name: \"number\"" + (kind == null ? "" : $", kind: \"{kind}\"") + "}}";

    [Test]
    [Arguments("[1, 2]", "int", "decimal")]
    [Arguments("[1, 2.5]", null, "decimal")]
    [Arguments("[1, 2.5]", "double", "decimal")]
    [Arguments("[1, 2]", "double", "int")]
    public async Task AListOfOneKind_DeclaredAnother_HasRowsOfTheOther(string rows, string? from, string to)
    {
        var result = await Run(As("a", rows, ListOf(from)), As("b", "%a%", ListOf(to)),
            "variable.set(Name=%first%, Value=%b[0]%)", "variable.set(Name=%last%, Value=%b[1]%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        foreach (var row in new[] { "first", "last" })
            await Assert.That((await Number(Ctx, row)).kind).IsEqualTo(to);
    }

    [Test]
    public async Task ARowThatDoesntFitTheKind_IsRefused()
    {
        var result = await Run(As("a", "[1, 2.5]", ListOf("double")), As("b", "%a%", ListOf("int")));
        await Assert.That(result.Success).IsTrue().Because(Why(result));

        var row = await Run("variable.set(Name=%row%, Value=%b[1]%)");
        await Assert.That(row.Success).IsFalse();
        await Assert.That(row.Error!.Key).IsEqualTo("FractionalToInteger").Because(row.Error.Message);
    }

    // ── a comma is in no number ──

    [Test]
    [Arguments("decimal")]
    [Arguments("double")]
    [Arguments("float")]
    [Arguments("half")]
    public async Task ATextWithAComma_IsNoNumber(string kind)
    {
        var result = await Run("variable.set(Name=%a%, Value=\"1,50\")", As("b", "%a%", Kind("number", kind)));

        await Assert.That(result.Success).IsFalse().Because("1,50 is not 150");
        await Assert.That(result.Error!.Key).IsEqualTo("NumberConversionFailed").Because(result.Error.Message);
        await Assert.That(await IsSet("b")).IsFalse();
    }

    // ── 12: already of the declared kind ──

    [Test]
    [Arguments("5", "number", "decimal")]
    [Arguments("\"# made up\"", "text", "md")]
    [Arguments("\"PT30S\"", "duration", "iso")]
    [Arguments("\"100 MB\"", "size", "si")]
    public async Task AValueOfTheDeclaredKind_IsTheSameObject(string value, string type, string kind)
    {
        var result = await Run(As("a", value, Kind(type, kind)), As("b", "%a%", Kind(type, kind)));

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        // what the two hold, before either is read: a literal kept unread is one literal, read by each for itself
        await Assert.That(ReferenceEquals((await Ctx.Variable.Get("a")).Peek(), (await Ctx.Variable.Get("b")).Peek())).IsTrue();
    }
}
