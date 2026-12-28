namespace PLang.Tests.App.Modules.schema;

/// <summary>
/// A schema file is a type. The steps are formal, run as a goal's (<see cref="variable.NeverSetFixture"/> holds that part),
/// with the schema files written beside the goal. A step that fails is recovered into variables: the error's key, message,
/// problems and whole text.
/// </summary>
public abstract class SchemaFixture : variable.NeverSetFixture
{
    protected const string User = """
        {
          "type": "object",
          "properties": {
            "name":  { "type": "string" },
            "email": { "type": "string" },
            "phone": { "type": "string" },
            "age":   { "type": "integer" }
          },
          "required": ["name", "email"]
        }
        """;

    protected const string Order = """
        {
          "type": "object",
          "properties": {
            "id": { "type": "integer" },
            "items": { "type": "array", "items": { "type": "object",
                       "properties": { "name": { "type": "string" }, "count": { "type": "integer" } },
                       "required": ["count"] } }
          }
        }
        """;

    protected const string Shipping = """
        {
          "type": "object",
          "properties": {
            "name": { "type": "string" },
            "address": { "type": "object", "properties": {
              "street": { "type": "string" }, "city": { "type": "string" }, "country": { "type": "string", "default": "IS" } } }
          }
        }
        """;

    protected const string Sent = "\"name\": \"Jon\", \"email\": \"jon@example.com\"";

    protected SchemaFixture()
    {
        File("createUser.schema.json", User);
        File("order.schema.json", Order);
        File("shipping.schema.json", Shipping);
    }

    /// <summary>The test <paramref name="test"/> (an Explicit one) of <typeparamref name="T"/>, run by this test binary
    /// in a process of its own: what ends a process takes no other test with it, and what it measures of the process is
    /// its own. A process that dies, hangs or fails answers no 0.</summary>
    protected internal static async Task Alone<T>(string test, long? memory = null, string? which = null)
    {
        var (code, said) = await Child(typeof(T), test, memory, which, System.TimeSpan.FromSeconds(120));
        await Assert.That(code).IsEqualTo(0).Because(Last(said));
    }

    /// <summary>Explicit tests of one class that don't disturb each other, run one after another in one process, which
    /// is started by whichever asks first. Each passes or fails by its own line; one the process never said had passed
    /// (it died, or hung) fails.</summary>
    protected internal sealed class Together(System.Type type, long? memory, params string[] tests)
    {
        private readonly System.Lazy<Task<(int Code, string Said)>> _child = new(() =>
            Child(type, "(" + string.Join("|", tests) + ")", memory, null, System.TimeSpan.FromSeconds(120 * tests.Length)));

        /// <summary>That <paramref name="test"/> passed there, each of its <paramref name="cases"/>.</summary>
        public async Task Passed(string test, int cases = 1)
        {
            await Assert.That(tests).Contains(test);
            var (_, said) = await _child.Value;
            // a test's own line: `passed Name (…)`, or `passed Name(case) (…)`
            var lines = System.Text.RegularExpressions.Regex.Matches(said,
                $@"^(passed|failed) {test}[ (]", System.Text.RegularExpressions.RegexOptions.Multiline);
            var failed = lines.FirstOrDefault(line => line.Groups[1].Value == "failed");
            await Assert.That(failed == null ? lines.Count : -1).IsEqualTo(cases).Because(failed == null
                ? Last(said) : said[failed.Index..System.Math.Min(said.Length, failed.Index + 1500)]);
        }
    }

    private static string Last(string said) => said.Length > 1500 ? said[^1500..] : said;

    private static async Task<(int Code, string Said)> Child(System.Type type, string filter, long? memory, string? which,
        System.TimeSpan longest)
    {
        var binary = System.IO.Path.Combine(System.AppContext.BaseDirectory, type.Assembly.GetName().Name!);
        if (System.OperatingSystem.IsWindows()) binary += ".exe";
        var start = new System.Diagnostics.ProcessStartInfo(binary)
        { RedirectStandardOutput = true, RedirectStandardError = true };
        // what would take the machine's memory is stopped at this much
        if (memory is { } limit) start.Environment["DOTNET_GCHeapHardLimit"] = "0x" + limit.ToString("X");
        // which case the test is to run, where one method holds several
        if (which != null) start.Environment[Case] = which;
        start.ArgumentList.Add("--treenode-filter");
        start.ArgumentList.Add($"/*/*/{type.Name}/{filter}");
        foreach (var argument in new[] { "--output", "Detailed", "--maximum-parallel-tests", "1" })
            start.ArgumentList.Add(argument);

        using var child = System.Diagnostics.Process.Start(start)!;
        var output = child.StandardOutput.ReadToEndAsync();
        var error = child.StandardError.ReadToEndAsync();
        try { await child.WaitForExitAsync().WaitAsync(longest); }
        catch (System.TimeoutException) { child.Kill(entireProcessTree: true); }
        await child.WaitForExitAsync();

        return (child.ExitCode, await output + await error);
    }

    protected internal const string Case = "PLANG_TEST_CASE";

    protected const string Store = "store", Snapshot = "snapshot";

    public static IEnumerable<string> Places() => [Store, Snapshot];

    /// <summary><c>%back%</c> is <c>%form%</c> kept in <paramref name="place"/> and read back, by an app that has read
    /// and held nothing. <paramref name="between"/> happens while it is kept. Handed on as it was read back, its content
    /// unread, when <paramref name="isUnread"/>.</summary>
    protected async Task Kept(string place, Action? between = null, bool isUnread = false)
    {
        if (place == Store)
        {
            var saved = await App.store.Set("kept", "value", await Ctx.Variable.Get("form"));
            await Assert.That(saved.Success).IsTrue().Because(saved.Error?.Message ?? "");
            between?.Invoke();
            Another();
            var back = await App.store.Get<global::app.type.item.@this>("kept", "value");
            await Assert.That(back.Success).IsTrue().Because(back.Error?.Message ?? "");
            await Ctx.Variable.Set("back", isUnread ? Unread(back) : await back.Value());
            return;
        }

        var text = await App.Snapshot(Ctx).Saved().Text(Ctx);
        between?.Invoke();
        Another();
        await App.Restore(await Ctx.Snapshot(text), Ctx);
        var form = await Ctx.Variable.Get("form");
        await Ctx.Variable.Set("back", isUnread ? Unread(form) : await form.Value());
    }

    // the error of reading it says the name it is asked by
    private global::app.data.@this Unread(global::app.data.@this data)
        => new("back", data.Peek() as global::app.type.item.@this, context: Ctx);

    protected string At(string name) => System.IO.Path.Combine(Dir, name);

    protected void File(string name, string content)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(At(name))!);
        System.IO.File.WriteAllText(At(name), content);
    }

    /// <summary>The file rewritten with a text as long, its time put back: a stat says it is the same file.</summary>
    protected void RewriteUnseen(string name, string from, string to)
    {
        System.Diagnostics.Debug.Assert(from.Length == to.Length);
        var time = System.IO.File.GetLastWriteTimeUtc(At(name));
        System.IO.File.WriteAllText(At(name), System.IO.File.ReadAllText(At(name)).Replace(from, to));
        System.IO.File.SetLastWriteTimeUtc(At(name), time);
    }

    private const string Recovery = "; on.error(Recovery=[variable.set(Name=%key%, Value=%!error.Key%), "
        + "variable.set(Name=%message%, Value=%!error.message%), variable.set(Name=%shown%, Value=\"%!error%\"), "
        + "variable.set(Name=%problems%, Value=%!error.validation.list%)])";

    /// <summary><c>%request%</c> is <paramref name="value"/>, then <c>set %form% = %request% as <paramref name="type"/></c>.
    /// The type is what the builder writes: a file's name, or <c>{name: …, kind: …, schema: …}</c>.</summary>
    protected static string[] Make(string value, string type = "createUser.schema.json") =>
    [
        $"variable.set(Name=%request%, Value={value})",
        $"variable.set(Name=%form%, Value=%request%, Type={(type.StartsWith('{') ? type : $"\"{type}\"")})",
    ];

    protected const string Orders = "{name: \"list\", kind: \"order.schema.json\"}";
    protected const string Users = "{name: \"list\", kind: \"createUser.schema.json\"}";
    protected const string Numbers = "{name: \"dict\", kind: \"number\"}";

    /// <summary>The steps run and succeeded.</summary>
    protected async Task Succeeds(params string[] steps)
    {
        var result = await Run(steps);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    /// <summary><c>%form%</c> made of <paramref name="value"/>.</summary>
    protected Task Made(string value, string type = "createUser.schema.json") => Succeeds(Make(value, type));

    /// <summary>The set is refused: one ValidationError; nothing it shows holds a value of <paramref name="sent"/>.</summary>
    protected async Task Refused(string value, string type = "createUser.schema.json", params string[] sent)
    {
        var steps = Make(value, type);
        steps[^1] += Recovery;
        var result = await Run(steps);

        var key = await Text("key");
        await Assert.That(key).IsEqualTo("ValidationError").Because($"{Why(result)} / {await Text("message")}");
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        foreach (var text in sent)
        {
            await Assert.That(await Text("message")).DoesNotContain(text);
            await Assert.That(await Text("shown")).DoesNotContain(text);
            foreach (var problem in await Problems())
                await Assert.That(problem.Message).DoesNotContain(text);
        }
    }

    /// <summary>The step stops, and its message holds each of <paramref name="words"/>.</summary>
    protected async Task Stops(string[] steps, params string[] words)
    {
        var result = await Run(steps);
        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        // a refusal, not a fault: a ServiceError is an exception of plang's own (140)
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        foreach (var word in words)
            await Assert.That(result.Error.Message).Contains(word);
    }

    protected async Task<global::app.data.@this> Read(string path)
        => await new global::app.type.item.variable.parser.@this("%" + path + "%", App.type.list).Whole!.Start(Ctx);

    /// <summary>What <paramref name="path"/> holds, as text; null when empty.</summary>
    protected async Task<string?> Text(string path)
    {
        var read = await Read(path);
        var value = await read.Value();
        // its letters, as plang gets a value's text: C#'s ToString() of what nobody has read is its type's name
        return value is null || value.IsNull ? null : await value.Letters(Ctx);
    }

    /// <summary>A step that reads <paramref name="path"/> goes on, and what it read is empty. <see cref="Text"/> answers
    /// null for an error too, so it can't say this.</summary>
    protected async Task ReadsEmpty(string path)
    {
        await Succeeds($"variable.set(Name=%read%, Value=\"<%{path}%>\")");
        await Assert.That(await Text("read")).IsEqualTo("<>");
    }

    protected async Task<string> Type(string path) =>(await Text(path + "!type")) ?? "";

    protected record Problem(string Field, string Rule, string Message);

    protected async Task<List<Problem>> Problems()
    {
        var count = int.Parse(await Text("problems.count") ?? "0");
        var problems = new List<Problem>();
        for (var i = 0; i < count; i++)
            problems.Add(new(await Text($"problems[{i}].field") ?? "", await Text($"problems[{i}].rule") ?? "",
                await Text($"problems[{i}].message") ?? ""));
        return problems;
    }

    protected async Task HasProblem(string field, string rule)
    {
        var problems = await Problems();
        await Assert.That(problems.Any(p => p.Field == field && p.Rule == rule)).IsTrue()
            .Because($"expected {field}/{rule}, got: {string.Join("; ", problems.Select(p => $"{p.Field}/{p.Rule}: {p.Message}"))}");
    }
}
