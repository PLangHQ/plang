namespace PLang.Tests.App.Modules.schema;

/// <summary>schema test.md row 38 (225): a value too deep to check is never taken for a checked one. By every way a
/// value is checked the step stops, saying it is nested too deep, `on error` catches it, the variable is as it was, and
/// the secret in the value is nowhere. Too deep both ways: past 64, and out of stack on a thread with a small one.</summary>
public class SchemaUncheckedTests : SchemaFixture
{
    internal const string Secret = "made-up-secret-7731";

    private const string Caught = "; on.error(Recovery=[variable.set(Name=%message%, Value=%!error.message%), "
        + "variable.set(Name=%shown%, Value=\"%!error%\"), variable.set(Name=%problems%, Value=%!error.validation.list%)])";

    // `node`: `next` is itself in `nots` `not` (an even count, so a value that is a node fits), `s` a secret.
    // `holder`: `f`, which an if/then says more of when `kind` is "on"; `g`, which no part names; rows of nodes.
    internal static void Schemas(Action<string, string> write, int nots)
    {
        var next = """{"$ref":"node.schema.json"}""";
        for (var i = 0; i < nots; i++) next = "{\"not\":" + next + "}";
        write("node.schema.json", "{\"type\":\"object\",\"properties\":{\"next\":" + next
            + ",\"s\":{\"type\":\"string\",\"format\":\"sensitive\"}}}");
        write("holder.schema.json", """
            {"type":"object","properties":{"kind":{"type":"string"},"f":{"$ref":"node.schema.json"},
              "g":{"$ref":"node.schema.json"},"rows":{"type":"array","items":{"$ref":"node.schema.json"}}},
             "if":{"required":["kind"],"properties":{"kind":{"const":"on"}}},"then":{"properties":{"f":{"type":"object"}}}}
            """);
    }

    // a node `deep` of `next` in one another, the secret at the top and at the bottom
    internal static string Node(int deep)
        => $$"""{"s":"{{Secret}}","next":""" + string.Concat(Enumerable.Repeat("{\"next\":", deep - 1))
            + $$"""{"s":"{{Secret}}"}""" + new string('}', deep);

    private global::app.type.item.@this Sends(string json) => (global::app.type.item.@this)Ctx.Json.Parse(
        System.Text.Json.JsonDocument.Parse(json, new System.Text.Json.JsonDocumentOptions { MaxDepth = 512 }).RootElement.Clone())!;

    /// <summary>One way a value is checked: what <c>%x%</c> is before, the step, and a path the step would have set.</summary>
    private sealed record Way(string Before, string Step, string Set);

    private static string Held(string kind) => $"variable.set(Name=%x%, Value={{kind: \"{kind}\", rows: [{{}}]}}, Type=\"holder.schema.json\")";

    private static readonly IReadOnlyDictionary<string, Way> Ways = new Dictionary<string, Way>
    {
        ["a field, its part applying"] = new(Held("on"), "variable.set(Name=%x.f%, Value=%deep%)", "x.f"),
        ["a field, its part not"] = new(Held("off"), "variable.set(Name=%x.f%, Value=%deep%)", "x.f"),
        ["a field no part names"] = new(Held("on"), "variable.set(Name=%x.g%, Value=%deep%)", "x.g"),
        ["a row set"] = new(Held("on"), "variable.set(Name=%x.rows[0]%, Value=%deep%)", "x.rows[0].next"),
        ["a row added"] = new(Held("on"), "list.add(ListName=%x.rows%, Value=%deep%)", "x.rows[1]"),
        ["as"] = new("variable.set(Name=%x%, Value=\"before\")",
            "variable.set(Name=%x%, Value=%deep%, Type=\"node.schema.json\")", "x.next"),
        ["is"] = new("variable.set(Name=%x%, Value=\"before\")",
            "condition.if(Left=%deep%, Operator=\"is\", Right=\"node.schema.json\") { variable.set(Name=%is%, Value=true) }", "is"),
        // as the file's content is read, not yet looked at
        ["a file read"] = new("file.read(Path=\"deep.json\"); variable.set(Name=%deep%, Value=%!data%); variable.set(Name=%x%, Value=\"before\")",
            "variable.set(Name=%x%, Value=%deep%, Type=\"node.schema.json\")", "x.next"),
    };

    // what `is` asks is the type the value has, and it checks nothing: those cases are apart. So is the file, whose
    // reading goes on on another thread, with a stack of its own
    public static IEnumerable<string> Checked() => Ways.Keys.Where(way => way is not ("is" or "a file read"));

    private const string Said = "variable.set(Name=%message%, Value=%!error.message%)";
    private const string Shown = "variable.set(Name=%shown%, Value=\"%!error%\")";

    private static string Recovering(params string[] steps) => $"goal.call(Name=\"Try\"); on.error(Recovery=[{string.Join(", ", steps)}])";

    // the step in `Try`, run by `check`: the value `deep` deep (wrong at the bottom when `bottom` says so) under a
    // schema of `nots`. What was written of `%x%` before it is answered
    private async Task<(global::app.data.@this Result, Way Way, string Before)> Tried(string name, string value, int nots,
        Func<Func<Task<global::app.data.@this>>, Task<global::app.data.@this>> check, string recovery)
    {
        var way = Ways[name];
        Schemas(File, nots);
        if (name == "a file read") File("deep.json", value);
        else await Ctx.Variable.Set("deep", Sends(value));
        await App.type.list.schema.Load("holder.schema.json", Ctx);
        await App.type.list.schema.Load("node.schema.json", Ctx);
        Listen();
        await Succeeds(way.Before);
        await Succeeds("output.write(Data=%x%)");
        var before = Output;
        await Goal("Try", way.Step);

        return (await check(() => Run(recovery)), way, before);
    }

    // the step stopped and was caught, `%x%` is as it was, and the secret is nowhere in what was said
    private async Task Untouched(global::app.data.@this result, Way way, string before)
    {
        await Assert.That(result.Success).IsTrue().Because($"`on error` catches it: {Why(result)}");
        await Assert.That(await IsSet("message")).IsTrue().Because("the step should stop");
        await Assert.That(await IsSet(way.Set)).IsFalse();
        await Succeeds("output.write(Data=%x%)");
        await Assert.That(Output[before.Length..]).IsEqualTo(before);
        foreach (var said in new[] { "shown", "message", "problems" })
            if (await IsSet(said)) await Succeeds($"output.write(Data=%{said}%)");
        await Assert.That(Output).DoesNotContain(Secret);
    }

    private async Task Stopped(string name, int deep, int nots, Func<Func<Task<global::app.data.@this>>, Task<global::app.data.@this>> check)
    {
        var (result, way, before) = await Tried(name, Node(deep), nots, check,
            Recovering(Said, Shown, "variable.set(Name=%problems%, Value=%!error.validation.list%)"));

        await Untouched(result, way, before);
        await Assert.That(await base.Held("message")).Contains("deep");
        // as every other refusal, it names the whole that was to be made or written into
        await Assert.That(await base.Held("message")).Contains(
            name.StartsWith("a row") ? "isn't a list<node" : name == "as" ? "isn't a node" : "isn't a holder");
    }

    private async Task AnswersNo(int deep, int nots, Func<Func<Task<global::app.data.@this>>, Task<global::app.data.@this>> check)
    {
        var (result, way, before) = await Tried("is", Node(deep), nots, check, Recovering(Said));

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await IsSet("message")).IsFalse().Because("`is` checks nothing, so there is nothing to stop it");
        await Assert.That(await IsSet(way.Set)).IsFalse();
        await Succeeds("output.write(Data=%x%)");
        await Assert.That(Output[before.Length..]).IsEqualTo(before);
        await Assert.That(Output).DoesNotContain(Secret);
    }

    // ── past 64 ──

    [Test]
    [MethodDataSource(nameof(Checked))]
    public async Task S838_Past64_Stops(string way) => await Stopped(way, deep: 70, nots: 2, run => run());

    [Test]
    public async Task S838_Past64_IsAnswersNo() => await AnswersNo(deep: 70, nots: 2, run => run());

    // the file can't be read, so nothing is checked and its own error stands. It has no validation list to read
    [Test]
    public async Task S838_Past64_AFileRead_Stops_WithItsOwnError()
    {
        var (result, way, before) = await Tried("a file read", Node(70), nots: 2, run => run(), Recovering(Said, Shown));

        await Untouched(result, way, before);
        await Assert.That(await base.Held("message")).Contains("depth");
    }

    [Test]
    [Arguments("message", Said)]
    [Arguments("shown", Shown)]
    public async Task S838_Past64_AFileRead_EachOfTheErrorsReadsAlone(string name, string recovery)
    {
        var (result, _, _) = await Tried("a file read", Node(70), nots: 2, run => run(), Recovering(recovery));

        await Assert.That(result.Success).IsTrue().Because($"the recovery's own error: {Why(result)}");
        await Assert.That(await base.Held(name)).Contains("depth");
    }

    // ── out of stack: under 64, on a thread whose stack can't hold the walk. Each in a process of its own, since a
    // stack that runs over ends one ──

    internal static Task<global::app.data.@this> OnASmallStack(Func<Task<global::app.data.@this>> run)
    {
        var answer = new TaskCompletionSource<global::app.data.@this>(TaskCreationOptions.RunContinuationsAsynchronously);
        new Thread(() =>
        {
            try { answer.SetResult(run().GetAwaiter().GetResult()); }
            catch (Exception e) { answer.SetException(e); }
        }, 512 * 1024).Start();
        return answer.Task;
    }

    [Test, Explicit]
    public async Task S838_OutOfStack_Inside()
        => await Stopped(System.Environment.GetEnvironmentVariable(Case)!, deep: 50, nots: 20, OnASmallStack);

    [Test]
    [MethodDataSource(nameof(Checked))]
    public Task S838_OutOfStack_Stops(string way)
        => Alone<SchemaUncheckedTests>(nameof(S838_OutOfStack_Inside), memory: 1L << 31, which: way);

    [Test, Explicit]
    public async Task S838_OutOfStackIs_Inside() => await AnswersNo(deep: 50, nots: 20, OnASmallStack);

    private static readonly Together Apart = new(typeof(SchemaUncheckedTests), 1L << 31,
        nameof(S838_OutOfStackIs_Inside), nameof(S838_Sweep_Inside));

    [Test]
    public Task S838_OutOfStack_IsAnswersNo() => Apart.Passed(nameof(S838_OutOfStackIs_Inside));

    // ── what guards the parted write (231): many shapes on the ordinary thread, each wrong at the bottom, none taken,
    // and each refusal says which of the two it is (242: nine shapes were too few). True whatever the stack is. Whether one runs out of it hangs on the frames of the build, so the small-stack cases
    // above only show that the process lives ──

    [Test, Explicit]
    public async Task S838_Sweep_Inside()
    {
        var taken = new List<string>();
        var at = 0;
        foreach (var nots in Enumerable.Range(40, 16))
            foreach (var deep in new[] { 45, 58 })
            {
                var node = $$"""{"$ref":"n{{at}}.schema.json"}""";
                var next = node;
                for (var i = 0; i < nots; i++) next = "{\"not\":" + next + "}";
                File($"n{at}.schema.json", "{\"type\":\"object\",\"properties\":{\"next\":" + next
                    + ",\"s\":{\"type\":\"string\",\"format\":\"sensitive\"}}}");
                File($"p{at}.schema.json", "{\"type\":\"object\",\"properties\":{\"k\":{\"type\":\"string\"},\"f\":" + node
                    + "},\"if\":{\"properties\":{\"k\":{\"const\":\"a\"}},\"required\":[\"k\"]},\"then\":{\"properties\":{\"f\":" + node + "}}}");
                await Ctx.Variable.Set("b", Sends("{\"f\":" + Wrong(deep) + "}"));
                await Succeeds($"variable.set(Name=%x%, Value={{k: \"a\"}}, Type=\"p{at}.schema.json\")");

                var result = await Run("variable.set(Name=%x.f%, Value=%b.f%)");

                if (result.Success) taken.Add($"`not` {nots}, {deep} deep");
                else
                {
                    var said = result.Error!.Message;
                    await Assert.That(said).DoesNotContain(Secret);
                    // any other failure is no answer: it is too deep to check, or what is wrong at the bottom
                    await Assert.That(said.Contains("nested too deep") || said.Contains(string.Join(".", Enumerable.Repeat("next", deep))))
                        .IsTrue().Because($"`not` {nots}, {deep} deep: {said[..Math.Min(said.Length, 600)]}");
                }
                at++;
            }
        await Assert.That(string.Join("; ", taken)).IsEqualTo("");
    }

    [Test]
    public Task S838_AWrongValue_IsTakenByNoShape() => Apart.Passed(nameof(S838_Sweep_Inside));

    // ── security's very shape (230): the `then` names `f` as the same node again, 44 `not`, and wrong at the bottom ──

    [Test, Explicit]
    public async Task S838_SecuritysShape_Inside()
    {
        var deep = int.Parse(System.Environment.GetEnvironmentVariable(Case)!);
        Schemas(File, 44);
        File("parted.schema.json", """
            {"type":"object","properties":{"k":{"type":"string"},"f":{"$ref":"node.schema.json"}},
             "if":{"properties":{"k":{"const":"a"}},"required":["k"]},"then":{"properties":{"f":{"$ref":"node.schema.json"}}}}
            """);
        await Ctx.Variable.Set("b", Sends("{\"f\":" + Wrong(deep) + "}"));
        await App.type.list.schema.Load("parted.schema.json", Ctx);
        await App.type.list.schema.Load("node.schema.json", Ctx);
        Listen();
        await Succeeds("variable.set(Name=%x%, Value={k: \"a\"}, Type=\"parted.schema.json\")", "output.write(Data=%x%)");
        var before = Output;
        await Goal("Try", "variable.set(Name=%x.f%, Value=%b.f%)");

        var result = await OnASmallStack(() => Run(Recovering(Said, Shown)));

        await Untouched(result, new Way("", "", "x.f"), before);
        await Assert.That(await base.Held("message")).Contains("deep");
    }

    [Test]
    [Arguments("45")]
    [Arguments("58")]
    public Task S838_SecuritysShape_Stops(string deep)
        => Alone<SchemaUncheckedTests>(nameof(S838_SecuritysShape_Inside), memory: 1L << 31, which: deep);

    // ── wrong at the bottom: that is never taken, whichever error it stops with ──

    // the bottom node's `next` is a number, which no node is; an even count of `not` carries that up to the top
    private static string Wrong(int deep)
        => Node(deep).Replace($$"""{"s":"{{Secret}}"}""", $$"""{"s":"{{Secret}}","next":5}""");

    public static IEnumerable<string> WithAWrongOne() => ["a field, its part applying", "a field, its part not", "a file read"];

    [Test] // what makes it wrong, where it can be checked to the bottom
    [MethodDataSource(nameof(WithAWrongOne))]
    public async Task S838_WrongAtTheBottom_AndShallow_Stops(string name)
    {
        var (result, way, before) = await Tried(name, Wrong(5), nots: 2, run => run(), Recovering(Said, Shown));

        await Untouched(result, way, before);
    }

    [Test, Explicit]
    public async Task S838_WrongAndDeep_Inside()
    {
        var (result, way, before) = await Tried(System.Environment.GetEnvironmentVariable(Case)!, Wrong(50), nots: 20,
            OnASmallStack, Recovering(Said, Shown));

        await Untouched(result, way, before);
    }

    [Test]
    [MethodDataSource(nameof(WithAWrongOne))]
    public Task S838_WrongAtTheBottom_AndDeep_Stops(string way)
        => Alone<SchemaUncheckedTests>(nameof(S838_WrongAndDeep_Inside), memory: 1L << 31, which: way);
}
