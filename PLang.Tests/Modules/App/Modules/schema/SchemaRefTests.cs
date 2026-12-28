using System.Net;
using app.module.http.code;

namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 2, rows 13-20: <c>$ref</c>, and data or files made to stall the check.</summary>
public class SchemaRefTests : SchemaRuleFixture
{
    // ── 13 ──

    [Test] // beside the schema, not beside the goal: the goal's own line.schema.json asks for another field
    public async Task S213_ARefToAFile_IsFromTheSchemasFolder()
    {
        File("line.schema.json", """{ "type": "object", "properties": { "other": { "type": "string" } }, "required": ["other"] }""");
        File("types/line.schema.json", """{ "type": "object", "properties": { "count": { "type": "integer" } }, "required": ["count"] }""");
        File("types/order.schema.json", """{ "type": "object", "properties": { "items": { "type": "array", "items": { "$ref": "line.schema.json" } } } }""");

        await Made("{items: [{count: \"2\"}]}", "types/order.schema.json");

        await Assert.That(await Type("form.items")).IsEqualTo("list<line>");
        await Refused("{items: [{}]}", "types/order.schema.json");
        await HasProblem("items[0].count", "required");
    }

    [Test]
    public async Task S213_ARefToDefs_IsCalledByItsName()
    {
        File(Rule, """
            { "type": "object",
              "$defs": { "line": { "type": "object", "properties": { "count": { "type": "integer" } }, "required": ["count"] } },
              "properties": { "items": { "type": "array", "items": { "$ref": "#/$defs/line" } } } }
            """);

        await Made("{items: [{count: \"2\"}]}", Rule);

        await Assert.That(await Type("form.items")).IsEqualTo("list<line>");
        await Assert.That(await Type("form.items[0].count")).StartsWith("number");
    }

    // ── 14 ──

    [Test]
    public async Task S214_TwoFilesThatNameEachOther_Work()
    {
        File("a.schema.json", """{ "type": "object", "properties": { "n": { "type": "integer" }, "b": { "$ref": "b.schema.json" } } }""");
        File("b.schema.json", """{ "type": "object", "properties": { "a": { "$ref": "a.schema.json" } } }""");

        await Made("{b: {a: {n: \"1\"}}}", "a.schema.json");
        await Assert.That(await Type("form.b.a.n")).StartsWith("number");

        await Refused("{b: {a: {n: \"sent-7731\"}}}", "a.schema.json", "sent-7731");
        await HasProblem("b.a.n", "type");
    }

    [Test]
    public async Task S214_ATypeThatNamesItself_Works()
    {
        File("branch.schema.json", """
            { "type": "object", "properties": { "name": { "type": "string" },
              "children": { "type": "array", "items": { "$ref": "branch.schema.json" } } } }
            """);

        await Made("{name: \"a\", children: [{name: \"b\", children: [{name: \"c\"}]}]}", "branch.schema.json");
        await Assert.That(await Text("form.children[0].children[0].name")).IsEqualTo("c");

        await Refused("{children: [{children: [{name: {x: 1}}]}]}", "branch.schema.json");
        await HasProblem("children[0].children[0].name", "type");
    }

    // ── 15, 16 ──

    private sealed class Wire : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent("{ \"type\": \"string\" }", System.Text.Encoding.UTF8, "application/json") });
        }
    }

    [Test]
    public async Task S215_ARefToAWebAddress_IsRefused_AndNothingIsAsked()
    {
        var wire = new Wire();
        App.Code.Register<IHttp>(new Default(wire) { Name = "wire" });
        App.Code.SetDefault<IHttp>("wire");

        await FileRefused("{\"$ref\": \"http://api.test/x.schema.json\"}", "$ref");

        await Assert.That(wire.Calls).IsEqualTo(0);
    }

    [Test]
    public async Task S216_ARefToAFileThatIsntThere_NamesBoth()
        => await FileRefused("{\"$ref\": \"gone.schema.json\"}", "gone.schema.json", Rule);

    // ── 17, 18 ──

    /// <summary><c>%n%</c> is <paramref name="depth"/> dicts, one inside the other under <c>next</c>.</summary>
    private async Task Nested(int depth, string leaf = "{}")
    {
        await Succeeds($"variable.set(Name=%n%, Value={leaf})");
        for (var i = 1; i < depth; i++)
            await Succeeds("variable.set(Name=%n%, Value={next: %n%})");
    }

    private void TwoWaysDown()
    {
        const string either = """
            { "type": "object", "additionalProperties": false, "properties": { "next": { "anyOf": [
                { "$ref": "a.schema.json" }, { "$ref": "b.schema.json" } ] } } }
            """;
        File("a.schema.json", either);
        File("b.schema.json", either);
    }

    [Test] // tried again at every level, 40 levels of two ways is 2^40
    public async Task S217_ATypeNamingItselfInAnyOf_AnswersAtOnce()
    {
        TwoWaysDown();
        await Nested(40, "{x: 1}");

        await Within(60, () => Refused("%n%", "a.schema.json"));
    }

    [Test]
    public async Task S217_AndOneThatFits_IsMade()
    {
        TwoWaysDown();
        await Nested(40);

        await Within(60, () => Made("%n%", "a.schema.json"));
    }

    private void Chain()
        => File("chain.schema.json", """{ "type": "object", "properties": { "next": { "$ref": "chain.schema.json" } } }""");

    [Test]
    public async Task S218_DataSixtyDeep_IsMade()
    {
        Chain();
        await Nested(60);

        await Made("%n%", "chain.schema.json");
    }

    [Test]
    public async Task S218_DataSixtyFiveDeep_IsRefused()
    {
        Chain();
        await Nested(65);

        await Refused("%n%", "chain.schema.json");
    }

    // ── 19 ──

    // How long is told against the machine's own pace, not by the clock: other work shares it. An ordinary input an eighth
    // the size runs first; work that grows with the rows takes about 8 times as long, work that grows with their square
    // 64 times or far more.

    private static string List(IEnumerable<string> rows) => "{\"v\": [" + string.Join(",", rows) + "]}";

    private async Task<double> Seconds(object value, int within, System.Func<Task>? work = null)
    {
        await Ctx.Variable.Set("big", value);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        await Within(within, work ?? (() => Made("%big%", Rule)));
        return clock.Elapsed.TotalSeconds;
    }

    /// <summary><paramref name="chosen"/>, of <paramref name="count"/> rows, takes no more than 24 times what
    /// <paramref name="ordinary"/> takes for an eighth of them.</summary>
    private async Task Grows(System.Func<int, object> ordinary, int count, object chosen, System.Func<Task>? work = null,
        double least = 0.25)
    {
        await Seconds(ordinary(1_000), within: 300);
        var small = await Seconds(ordinary(count / 8), within: 300);
        // never less than 6 seconds: a full run slows the quick ones well past what the small run shows of it, and the
        // quickest fault, the dates', takes 12
        var bound = 24 * System.Math.Max(small, least);

        var big = await Seconds(chosen, within: (int)System.Math.Ceiling(bound), work);

        System.Console.Out.WriteLine($"19b: {count} values, {big:F1}s; an eighth of ordinary ones, {small:F2}s");
        await Assert.That(big).IsLessThan(bound);
    }

    private const string UniqueWholes = "{\"type\": \"array\", \"items\": {\"type\": \"integer\"}, \"uniqueItems\": true}";

    private static string Wholes(int count) => List(Enumerable.Range(0, count).Select(i => Invariant(i)));

    [Test]
    public async Task S219_UniqueItems_OnAHundredThousandRows_TakesSeconds()
    {
        Field(UniqueWholes);

        // never less than 60 s: 0.5 s here, several on a machine at a tenth of its speed; every row compared with every
        // other takes more than 6 minutes
        await Grows(Wholes, 100_000, Wholes(100_000), least: 2.5);
    }

    [Test]
    public async Task S219_AndFindsTheOneThatIsTwice()
    {
        Field(UniqueWholes);

        await Grows(Wholes, 100_000, List(Enumerable.Range(0, 100_000).Append(99_999).Select(i => Invariant(i))),
            work: async () =>
            {
                await Refused("%big%", Rule);
                await HasProblem("v", "uniqueItems");
            }, least: 2.5);
    }

    // ── 19a: different numbers with one hash (56) ──

    private const string UniqueNumbers = "{\"type\": \"array\", \"items\": {\"type\": \"number\"}, \"uniqueItems\": true}";

    private Task Sent(IEnumerable<string> rows, double least = 0.25)
    {
        Field(UniqueNumbers);
        return Grows(Wholes, 100_000, List(rows), least: least);
    }

    // Never less than 60 s, as its sister: the small run it is measured against may land in a quiet moment
    [Test] // .NET's hash of a double is its two halves xor each other: the same halves give 0, whatever they are
    public async Task S219a_DoublesWithOneHash_TakeSeconds()
    {
        var doubles = Enumerable.Range(1, 100_000).Select(i =>
        {
            var half = 0x3FF0_0000 + i;
            return System.BitConverter.Int64BitsToDouble(((long)half << 32) | (uint)half);
        }).ToList();
        await Assert.That(doubles.Select(number => number.GetHashCode()).Distinct().Count()).IsEqualTo(1);
        await Sent(doubles.Select(number => Invariant(number, "R")), least: 2.5);
    }

    // a long's hash folds the same way, and these are all 0 by it. Never less than 60 s, as its sister: 0.5 to 1.2 s here,
    // and under a full run it has passed 6; with .NET's own hash of a long, every row is compared with every other (242)
    [Test]
    public async Task S219a_WholeNumbersThatLandTogether_TakeSeconds()
        => await Sent(Enumerable.Range(1, 100_000).Select(i => Invariant(((long)i << 32) | (uint)i)), least: 2.5);

    // ── 19b: two halves chosen against HashCode.Combine (63) ──
    // Combine's seed only shifts where such values land, never whether they land together.

    // `one` is which hash they land on: each is 131,072 values with a hash of their own
    private static IEnumerable<ulong> Chosen(uint one = 0)
    {
        for (uint j = 0; j < 131_072; j++)
        {
            var low = unchecked((j << 15) * 2828982549u);
            var high = unchecked((one - j * 668265263u) * 2828982549u);
            yield return ((ulong)high << 32) | low;
        }
    }

    private async Task Taken(string item, IEnumerable<string> rows, System.Func<int, string> ordinary)
    {
        Field("{\"type\": \"array\", \"items\": " + item + ", \"uniqueItems\": true}");
        var sent = rows.Take(100_000).ToList();

        await Grows(count => List(Enumerable.Range(1, count).Select(ordinary)), sent.Count, List(sent));
    }

    private static string Invariant(System.IFormattable value, string? format = null)
        => value.ToString(format, System.Globalization.CultureInfo.InvariantCulture);

    // each times itself; they run one after another, in a process where nothing else does
    private static readonly Together Chosens = new(typeof(SchemaRefTests), null, nameof(Alone_ChosenDoubles),
        nameof(Alone_ChosenWholeNumbers), nameof(Alone_ChosenDates), nameof(Alone_ChosenDurations), nameof(Alone_ChosenBinaries));

    [Test]
    public async Task S219b_Doubles_TakeSeconds()
        => await Chosens.Passed(nameof(Alone_ChosenDoubles));

    [Test, Explicit]
    public async Task Alone_ChosenDoubles()
        => await Taken("{\"type\": \"number\"}", Chosen().Select(bits => System.BitConverter.UInt64BitsToDouble(bits))
            .Where(double.IsFinite).Select(number => Invariant(number, "R")), i => Invariant(i * 1.5, "R"));

    [Test]
    public async Task S219b_WholeNumbers_TakeSeconds()
        => await Chosens.Passed(nameof(Alone_ChosenWholeNumbers));

    [Test, Explicit]
    public async Task Alone_ChosenWholeNumbers()
        => await Taken("{\"type\": \"integer\"}", Chosen().Select(bits => Invariant(unchecked((long)bits))), i => Invariant(i));

    [Test] // a date's ticks end in the year 9999: about one in six of the chosen values is one
    public async Task S219b_Dates_TakeSeconds()
        => await Chosens.Passed(nameof(Alone_ChosenDates));

    [Test, Explicit]
    public async Task Alone_ChosenDates()
        => await Taken("{\"type\": \"string\", \"format\": \"date-time\"}",
            Chosen().Concat(Chosen(1)).Where(bits => bits <= (ulong)System.DateTime.MaxValue.Ticks)
                .Select(bits => "\"" + Invariant(new System.DateTime((long)bits, System.DateTimeKind.Utc), "O") + "\""),
            // about one in six is a date, so two hashes' worth of them, some 22,000 each: with one hash for each, twice the
            // 9 to 22 seconds one of them takes in Release, against 6; under 1 without (242)
            i => "\"" + Invariant(System.DateTime.UnixEpoch.AddSeconds(i), "O") + "\"");

    [Test]
    public async Task S219b_Durations_TakeSeconds()
        => await Chosens.Passed(nameof(Alone_ChosenDurations));

    [Test, Explicit]
    public async Task Alone_ChosenDurations()
        => await Taken("{\"type\": \"string\", \"format\": \"duration\"}", Chosen().Select(bits =>
            "\"" + System.Xml.XmlConvert.ToString(System.TimeSpan.FromTicks(unchecked((long)bits))) + "\""),
            i => "\"" + System.Xml.XmlConvert.ToString(System.TimeSpan.FromSeconds(i)) + "\"");

    [Test]
    public async Task S219b_Binaries_TakeSeconds()
        => await Chosens.Passed(nameof(Alone_ChosenBinaries));

    [Test, Explicit] // the 8 bytes, low half first: no word of a schema says binary, so the values come as they are
    public async Task Alone_ChosenBinaries()
    {
        Field("{\"type\": \"array\", \"uniqueItems\": true}");
        static object Binaries(IEnumerable<ulong> words)
            => new Dictionary<string, object?> { ["v"] = words.Select(bits => (object?)System.BitConverter.GetBytes(bits)).ToList() };

        var sent = Binaries(Chosen().Take(100_000));
        await Ctx.Variable.Set("big", sent);
        await Assert.That(await Type("big.v[0]")).IsEqualTo("binary");

        await Grows(count => Binaries(Enumerable.Range(1, count).Select(i => unchecked((ulong)i * 0x9E37_79B9_7F4A_7C15))),
            100_000, sent);
    }

    // ── 19c: equal values written differently are the same ──

    [Test]
    [Arguments("{\"type\": \"number\"}", "[1, 1.0]")]
    [Arguments("{\"type\": \"number\"}", "[0.0, -0.0]")]
    [Arguments("{\"type\": \"string\", \"format\": \"date-time\"}", "[\"2026-01-01T10:00:00+00:00\", \"2026-01-01T12:00:00+02:00\"]")]
    [Arguments("{\"type\": \"array\", \"items\": {\"type\": \"number\"}}", "[[1], [1.0]]")]
    [Arguments("{\"type\": \"array\", \"items\": {\"type\": \"number\"}}", "[[0.0], [-0.0]]")]
    [Arguments("{\"type\": \"array\", \"items\": {\"type\": \"string\", \"format\": \"date-time\"}}",
        "[[\"2026-01-01T10:00:00+00:00\"], [\"2026-01-01T12:00:00+02:00\"]]")]
    public async Task S219c_EqualValuesWrittenDifferently_AreTheSame(string item, string value)
        => await Breaks("{\"type\": \"array\", \"items\": " + item + ", \"uniqueItems\": true}", value, "uniqueItems");

    // ── 19d: two different images fit (two equal ones go with `==`, to the cleanup branch) ──

    private const string Gif = "R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7";
    private const string OtherGif = "R0lGODlhAQABAIAAAP8AAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7";
    private const string UniqueImages =
        "{\"type\": \"array\", \"items\": {\"type\": \"string\", \"format\": \"image/gif\"}, \"uniqueItems\": true}";

    [Test]
    public async Task S219d_TwoImagesThatDiffer_Fit()
        => await Fits(UniqueImages, $"[\"{Gif}\", \"{OtherGif}\"]");

    // ── 20 ──

    [Test] // by backtracking this takes 2^40 steps
    public async Task S220_APatternMadeToStall_AnswersAtOnce()
        => await Within(60, () => Breaks("{\"type\": \"string\", \"pattern\": \"^(a+)+$\"}",
            "\"" + new string('a', 40) + "!\"", "pattern"));
}
