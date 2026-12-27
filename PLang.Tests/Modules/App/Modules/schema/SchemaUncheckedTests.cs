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

    public static IEnumerable<string> Names() => Ways.Keys;

    // `deep` deep, under a schema of `nots`, checked by `check` (which runs the step's goal)
    private async Task Stopped(string name, int deep, int nots, Func<Func<Task<global::app.data.@this>>, Task<global::app.data.@this>> check)
    {
        var way = Ways[name];
        Schemas(File, nots);
        if (name == "a file read") File("deep.json", Node(deep));
        else await Ctx.Variable.Set("deep", Sends(Node(deep)));
        await App.type.list.schema.Load("holder.schema.json", Ctx);
        await App.type.list.schema.Load("node.schema.json", Ctx);
        Listen();
        await Succeeds(way.Before);
        await Succeeds("output.write(Data=%x%)");
        var before = Output;
        await Goal("Try", way.Step);

        var result = await check(() => Run("goal.call(Name=\"Try\")" + Caught));

        await Assert.That(result.Success).IsTrue().Because($"`on error` catches it: {Why(result)}");
        await Assert.That(await IsSet("message")).IsTrue().Because("the step should stop");
        await Assert.That(await base.Held("message")).Contains("deep");
        await Assert.That(await IsSet(way.Set)).IsFalse();
        await Succeeds("output.write(Data=%x%)");
        await Assert.That(Output[before.Length..]).IsEqualTo(before);
        await Succeeds("output.write(Data=%shown%)", "output.write(Data=%message%)", "output.write(Data=%problems%)");
        await Assert.That(Output).DoesNotContain(Secret);
    }

    // ── past 64 ──

    [Test]
    [MethodDataSource(nameof(Names))]
    public async Task S838_Past64_Stops(string way) => await Stopped(way, deep: 70, nots: 2, run => run());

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
    [MethodDataSource(nameof(Names))]
    public Task S838_OutOfStack_Stops(string way)
        => Alone<SchemaUncheckedTests>(nameof(S838_OutOfStack_Inside), memory: 1L << 31, which: way);
}
