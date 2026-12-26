namespace PLang.Tests.App.Modules.schema;

/// <summary>What the rules of one value do at their edges, where a wrong answer would let a value through or end the
/// program.</summary>
public class SchemaRuleEdgeTests : SchemaRuleFixture
{
    private const string Big = "9999999999999999999999999999999999999999";

    [Test] // a character is one, also one C# holds as two
    public async Task ACharacterOutsideTheFirstPlane_IsOne()
    {
        await Fits("{\"type\": \"string\", \"maxLength\": 1}", "\"😀\"");
        await Breaks("{\"type\": \"string\", \"minLength\": 2}", "\"😀\"", "minLength", "2");
    }

    [Test] // `$` is the end of the text, not a line break before it
    public async Task APatternsEnd_IsTheTextsEnd()
    {
        const string three = "{\"type\": \"string\", \"pattern\": \"^[0-9]{3}$\"}";
        await Breaks(three, "\"123\\n\"", "pattern");
        await Fits(three, "\"123\"");
        await Fits("{\"type\": \"string\", \"pattern\": \"^[$]5\\\\$$\"}", "\"$5$\"");
    }

    [Test] // an integer larger than any decimal is compared, and doesn't overflow
    [Arguments("{\"type\": \"number\", \"minimum\": 1.5}", null)]
    [Arguments("{\"type\": \"number\", \"maximum\": 1.5}", "maximum")]
    [Arguments("{\"type\": \"number\", \"multipleOf\": 0.5}", null)]
    [Arguments("{\"type\": \"number\", \"multipleOf\": 0.7}", "multipleOf")]
    [Arguments("{\"type\": \"number\", \"enum\": [1.5]}", "enum")]
    public async Task ANumberLargerThanAnyDecimal_IsAsked(string field, string? word)
    {
        File("sent.json", $"{{\"v\": {Big}}}");
        Field(field);
        await Succeeds("file.read(Path=\"sent.json\"); variable.set(Name=%request%, Value=%!data%)");

        var result = await Run($"variable.set(Name=%form%, Value=%request%, Type=\"{Rule}\")");

        if (word == null) await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
        else await Assert.That(result.Error!.Message).Contains(word == "maximum" ? "at most 1.5" : word == "enum" ? "1.5" : "multiple of 0.7");
    }

    [Test] // what is the same: the values in them, letters as written, whatever the order of an object's names
    [Arguments("[{\"a\": 1, \"b\": \"x\"}, {\"b\": \"x\", \"a\": 1}]", true)]
    [Arguments("[{\"a\": \"x\"}, {\"a\": \"X\"}]", false)]
    [Arguments("[1, 1.0]", true)]
    [Arguments("[1, \"1\"]", false)]
    [Arguments("[[1, [2]], [1, [2]]]", true)]
    [Arguments("[[1, 2], [2, 1]]", false)]
    [Arguments("[null, null]", true)]
    [Arguments("[true, true]", true)]
    public async Task UniqueItems_OfAnything_AsRead(string sent, bool same)
    {
        File("sent.json", $"{{\"v\": {sent}}}");
        Field("{\"type\": \"array\", \"uniqueItems\": true}");

        await Succeeds("file.read(Path=\"sent.json\"); variable.set(Name=%request%, Value=%!data%)");
        var result = await Run($"variable.set(Name=%form%, Value=%request%, Type=\"{Rule}\")");

        await Assert.That(result.Success).IsEqualTo(!same).Because(result.Error?.Message ?? "taken");
    }

    [Test]
    public async Task AnEnum_OfObjects_AndNull()
    {
        const string field = "{\"enum\": [{\"a\": 1}, null]}";
        await Fits(field, "{a: 1}");
        await Fits(field, "null");
        await Breaks(field, "{a: 2}", "enum");
    }

    [Test] // the fields the schema names by their own, any other by what additionalProperties says
    public async Task AdditionalProperties_BesideTheFields()
    {
        const string field = "{\"type\": \"object\", \"properties\": {\"name\": {\"type\": \"string\"}}, \"additionalProperties\": {\"type\": \"integer\", \"minimum\": 1}}";
        await Fits(field, "{name: \"a\", x: \"2\"}");
        await Assert.That(await Type("form.v.x")).StartsWith("number");
        await Breaks(field, "{name: \"a\", x: 0}", "minimum", at: "v.x");
        await Breaks("{\"type\": \"object\", \"additionalProperties\": false}", "{x: 0}", "additionalProperties", at: "v.x");
    }

    [Test] // a date is said in a text
    public async Task AFormat_SentANumber_IsAProblem()
        => await Breaks("{\"type\": \"string\", \"format\": \"date-time\"}", "42", "format");

    [Test]
    [Arguments("/etc/passwd")]
    [Arguments("example.com")]
    [Arguments("http://a b")]
    [Arguments("http://a.test/ ")]
    [Arguments("http://a.test/\u2028")]
    [Arguments("http://a.test/\u0090")]
    public async Task APath_IsNoUri(string sent)
        => await Breaks("{\"type\": \"string\", \"format\": \"uri\"}", $"\"{sent}\"", "format");

    [Test]
    [Arguments("Jon <jon@example.com>")]
    [Arguments("jon@example.com, b@example.com")]
    public async Task MoreThanAnAddress_IsNoEmail(string sent)
        => await Breaks("{\"type\": \"string\", \"format\": \"email\"}", $"\"{sent}\"", "format");

    [Test] // a secret's length is asked, and nothing of it is told
    public async Task ASecret_IsAskedItsLength()
        => await Breaks("{\"type\": \"string\", \"format\": \"sensitive\", \"minLength\": 12}", "\"sent-7731\"", "minLength", "12", sent: ["sent-7731"]);

    [Test] // a value that was made, then set anew with what breaks a rule
    public async Task AValueAlreadyMade_IsAskedAgain()
    {
        await Fits("{\"type\": \"string\", \"format\": \"date-time\", \"minLength\": 5}", "\"2026-12-24T10:00:00Z\"");
        await Succeeds($"variable.set(Name=%again%, Value=%form%, Type=\"{Rule}\")");

        await Fits("{\"type\": \"string\", \"format\": \"image/gif\"}", "\"R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7\"");
        await Succeeds($"variable.set(Name=%again%, Value=%form%, Type=\"{Rule}\")");
        await Assert.That(await Type("again.v")).IsEqualTo("image<gif>");
    }

    [Test] // a file of one value keeps its rules and its name
    public async Task AFileOfOneValue_HasItsRules()
    {
        File("age.schema.json", "{\"type\": \"integer\", \"minimum\": 18}");
        File("born.schema.json", "{\"type\": \"string\", \"format\": \"date\"}");

        await Stops(["variable.set(Name=%a%, Value=12, Type=\"age.schema.json\")"], "at least 18");
        await Succeeds("variable.set(Name=%a%, Value=\"18\", Type=\"age.schema.json\")",
            "variable.set(Name=%b%, Value=\"2026-12-24\", Type=\"born.schema.json\")");
        await Is("a", "age", true);
        await Is("b", "born", true);
        await Is("b", "date", true);
    }

    [Test] // whatever type its format makes, made of a text or of a value that is the type already
    [Arguments("date", "2026-12-24", "date")]
    [Arguments("date-time", "2026-12-24T10:00:00Z", "datetime")]
    [Arguments("time", "12:30:00", "time")]
    [Arguments("duration", "P1D", "duration")]
    [Arguments("uuid", "9b2e3c1a-1f0e-4d7a-9c3b-2a1f0e4d7a9c", "guid")]
    [Arguments("sensitive", "made-up-4471", "sensitive")]
    [Arguments("email", "jon@example.com", "text")]
    [Arguments("image/gif", "R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7", "image")]
    public async Task AFileOfOneFormat_HasItsName(string format, string value, string type)
    {
        File("one.schema.json", $"{{\"type\": \"string\", \"format\": \"{format}\"}}");
        File("other.schema.json", $"{{\"type\": \"string\", \"format\": \"{format}\"}}");
        File("sent.json", $"{{\"v\": \"{value}\"}}");

        await Succeeds("file.read(Path=\"sent.json\"); variable.set(Name=%sent%, Value=%!data%)",
            "variable.set(Name=%a%, Value=%sent.v%, Type=\"one.schema.json\")",
            "variable.set(Name=%b%, Value=%a%, Type=\"other.schema.json\")");

        await Is("a", "one", true);
        await Is("a", type, true);
        await Is("b", "other", true);
        await Is("b", "one", false);
    }

    [Test] // a rule that is written wrong is the file's error
    [Arguments("{\"type\": \"string\", \"minLength\": -1}", "minLength")]
    [Arguments("{\"type\": \"string\", \"minLength\": 1.5}", "minLength")]
    [Arguments("{\"type\": \"string\", \"minLength\": \"1\"}", "minLength")]
    [Arguments("{\"type\": \"string\", \"minLength\": 99999999999}", "minLength")]
    [Arguments("{\"type\": \"number\", \"multipleOf\": 0}", "multipleOf")]
    [Arguments("{\"type\": \"number\", \"minimum\": \"a\"}", "minimum")]
    [Arguments("{\"type\": \"string\", \"pattern\": \"(\"}", "pattern")]
    [Arguments("{\"type\": \"string\", \"pattern\": \"(a)\\\\1\"}", "pattern")]
    [Arguments("{\"type\": \"array\", \"uniqueItems\": 1}", "uniqueItems")]
    [Arguments("{\"enum\": []}", "enum")]
    [Arguments("{\"type\": \"integer\", \"enum\": [\"a\"]}", "enum")]
    [Arguments("{\"type\": \"integer\", \"format\": \"date\"}", "format")]
    [Arguments("{\"type\": \"string\", \"format\": \"application/json\"}", "format")]
    [Arguments("{\"type\": \"string\", \"minLength\": 3, \"default\": \"a\"}", "default")]
    public async Task ARuleWrittenWrong_IsAnErrorInTheFile(string field, string word)
        => await FileRefused(field, Rule, word);

    [Test] // what json schema says of a pattern, where .NET would take more
    [Arguments("^\\\\d+$", "123", true)]
    [Arguments("^\\\\d+$", "١٢٣", false)]
    [Arguments("^\\\\w+$", "a_9", true)]
    [Arguments("^\\\\w+$", "þ", false)]
    [Arguments("^.+$", "a\\u2028b", false)]
    [Arguments("^.+$", "a\\rb", false)]
    [Arguments("^.+$", "þú", true)]
    [Arguments("^[\\\\d-]+$", "1-2", true)]
    [Arguments("^[\\\\d-]+$", "١-", false)]
    [Arguments("^[^\\\\d]+$", "١", true)]
    [Arguments("^\\\\D+$", "١", true)]
    [Arguments("^\\\\D+$", "1", false)]
    [Arguments("^[\\\\D5]+$", "a5١", true)]
    [Arguments("^[\\\\D5]+$", "6", false)]
    [Arguments("^\\\\W+$", "þ-", true)]
    [Arguments("^\\\\W+$", "_", false)]
    [Arguments("^[\\\\W5]+$", "þ5", true)]
    [Arguments("^[\\\\W5]+$", "b", false)]
    [Arguments("^\\\\p{L}+$", "Þór", true)]
    [Arguments("^[.]$", "a", false)]
    [Arguments("^\\\\\\\\d$", "\\\\d", true)]
    public async Task APattern_IsWhatJsonSchemaSays(string pattern, string sent, bool fits)
    {
        File("sent.json", $"{{\"v\": \"{sent}\"}}");
        Field($"{{\"type\": \"string\", \"pattern\": \"{pattern}\"}}");
        await Succeeds("file.read(Path=\"sent.json\"); variable.set(Name=%request%, Value=%!data%)");

        var result = await Run($"variable.set(Name=%form%, Value=%request%, Type=\"{Rule}\")");

        await Assert.That(result.Success).IsEqualTo(fits).Because(result.Error?.Message ?? "taken");
    }

    // Values that differ, made so that the hash .NET gives them is one for them all.
    private static object Chosen(string type, int n) => type switch
    {
        "number" => System.BitConverter.Int64BitsToDouble(((long)(0x3FF00000 + n) << 32) | (uint)(0x3FF00000 + n)),
        "guid" => new System.Guid(n, 0, 0, System.BitConverter.GetBytes((long)n << 32)),
        "datetime" => new System.DateTimeOffset(((0x08D00000L ^ n) << 32) | (uint)n, System.TimeSpan.Zero),
        "duration" => new System.TimeSpan(((long)n << 32) | (uint)n),
        _ => throw new System.ArgumentException(type),
    };

    [Test] // with one hash for them all, a look for one among 100,000 is a compare with each
    [Arguments("number")]
    [Arguments("guid")]
    [Arguments("datetime")]
    [Arguments("duration")]
    public async Task ValuesChosenToShareAHash_DontShareOne(string type)
    {
        var values = Enumerable.Range(1, 1000).Select(n => App.type.list[type].Make(Chosen(type, n), Ctx)).ToList();

        await Assert.That(Enumerable.Range(1, 1000).Select(n => Chosen(type, n).GetHashCode()).Distinct().Count()).IsLessThan(10);
        await Assert.That(values.Select(value => value.GetHashCode()).Distinct().Count()).IsGreaterThan(990);
    }

    // Eight bytes whose two halves a hash that adds them up can't tell apart, whatever number it starts from: the first
    // moves only the top bits of the sum, and the second takes that away again.
    private static byte[] Halves(int n)
    {
        const uint second = 3266489917, first = 668265263;
        uint inverse = second;
        for (var i = 0; i < 5; i++) inverse *= 2 - second * inverse;
        var high = (uint)(n % 32768) << 17;
        var one = inverse * high;
        // the first half's move, turned 17 to the left and multiplied, is what the second half has to undo
        var moved = System.Numerics.BitOperations.RotateLeft(high, 17) * first;
        return [.. System.BitConverter.GetBytes(one), .. System.BitConverter.GetBytes(inverse * (0u - moved))];
    }

    [Test]
    [Arguments("binary")]
    [Arguments("number")]
    [Arguments("duration")]
    [Arguments("list")]
    public async Task HalvesChosenToCancel_DontShareAHash(string type)
    {
        object Of(byte[] bytes) => type switch
        {
            "binary" => bytes,
            "number" => new System.Numerics.BigInteger(bytes),
            "duration" => new System.TimeSpan(System.BitConverter.ToInt64(bytes)),
            _ => bytes,
        };
        var same = new global::app.type.rule.same(Ctx);
        var hashes = Enumerable.Range(1, 1000).Select(n => type == "list"
            ? same.GetHashCode(new global::app.type.item.list.@this([App.type.list["binary"].Make(Halves(n), Ctx)], App.type.list["list"]))
            : App.type.list[type].Make(Of(Halves(n)), Ctx).GetHashCode());

        await Assert.That(hashes.Distinct().Count()).IsGreaterThan(990);
    }

    [Test] // equal numbers are the same, however each is held
    [Arguments("[1, 1.0]")]
    [Arguments("[1.50, 1.5]")]
    [Arguments("[0, -0.0]")]
    public async Task UniqueItems_OfOneNumberWrittenTwoWays_AreTheSame(string sent)
        => await Breaks("{\"type\": \"array\", \"uniqueItems\": true}", sent, "uniqueItems");

    [Test] // no `type` is any value, and its rule is kept
    public async Task AdditionalProperties_WithARuleAndNoType_IsAsked()
    {
        const string field = "{\"type\": \"object\", \"additionalProperties\": {\"enum\": [\"a\", \"b\"]}}";
        await Fits(field, "{x: \"a\"}");
        await Breaks(field, "{x: \"c\"}", "enum", at: "v.x");

        const string rows = "{\"type\": \"object\", \"additionalProperties\": {\"type\": \"array\", \"items\": {\"enum\": [\"a\"]}}}";
        await Fits(rows, "{x: [\"a\"]}");
        await Breaks(rows, "{x: [\"c\"]}", "enum", at: "v.x[0]");
    }

    [Test] // any other field is taken, as it came
    public async Task AdditionalProperties_OfAnyValue_TakesTheOtherFields()
    {
        await Fits("{\"type\": \"object\", \"properties\": {\"n\": {\"type\": \"integer\"}}, \"additionalProperties\": {}}", "{n: \"1\", x: [2], y: \"b\"}");

        await Assert.That(await Text("form.v.y")).IsEqualTo("b");
        await Assert.That(await Text("form.v.x[0]")).IsEqualTo("2");
        await Assert.That(await Type("form.v.n")).StartsWith("number");
    }

    [Test] // kept as it was sent, and a name nobody sent is still no field
    [Arguments("true")]
    [Arguments("{}")]
    [Arguments("{\"description\": \"any\"}")]
    public async Task AdditionalProperties_True_KeepsTheOtherFields(string open)
    {
        File("open.schema.json", $"{{\"type\": \"object\", \"properties\": {{\"n\": {{\"type\": \"integer\"}}}}, \"additionalProperties\": {open}}}");
        await Made("{n: \"1\", x: \"2\"}", "open.schema.json");

        await Assert.That(await Text("form.x")).IsEqualTo("2");
        await Assert.That(await Type("form.x")).IsEqualTo("text");
        await Stops(["variable.set(Name=%a%, Value=%form.y%)"], "y");
        await Is("form", "open", true);
    }

    [Test] // a dict of one type: its own members, then any name is empty
    public async Task ADictOfOneType_AnswersANameItDoesntHold_AsEmpty()
    {
        await Made("{kiwi: \"1\"}", "{name: \"dict\", kind: \"number\"}");

        await Assert.That(await Text("form.count")).IsEqualTo("1");
        await Succeeds("variable.set(Name=%a%, Value=%form.pear%)");
        await Assert.That(await Text("a")).IsNull();
        await Assert.That(await Type("form.pear")).IsEqualTo("number");
        await Succeeds("variable.set(Name=%form.pear%, Value=3, Default=true)");
        await Assert.That(await Text("form.pear")).IsEqualTo("3");

        await Made("{}", "{name: \"dict\", schema: {rates: {name: \"dict\", kind: \"number\"}}}");
        await Succeeds("variable.set(Name=%a%, Value=%form.rates.kiwi%)");
        await Assert.That(await Text("a")).IsNull();
    }

    [Test] // plang has a kind of this name
    [Arguments("order")]
    public async Task ASchemaNamedAsPlangsOwn_IsAskedFirst(string name)
    {
        File($"{name}.schema.json", "{\"type\": \"object\", \"properties\": {\"id\": {\"type\": \"integer\"}}}");

        await Made("{id: 1}", $"{name}.schema.json");

        await Is("form", name, true);
    }

    [Test] // a null nobody said anything of is kept too, and a field inside another file's words
    public async Task AdditionalProperties_True_KeepsANull_AndOneInAField()
    {
        await Fits("{\"type\": \"object\", \"properties\": {}, \"additionalProperties\": true}", "{x: null}");
        await Assert.That(await Text("form.v.count")).IsEqualTo("1");

        await Fits("{\"type\": [\"object\", \"null\"], \"properties\": {\"n\": {\"type\": \"integer\"}}, \"additionalProperties\": true}", "{x: \"2\"}");
        await Assert.That(await Text("form.v.x")).IsEqualTo("2");
        await Stops(["variable.set(Name=%a%, Value=%form.v.y%)"], "y");
    }

    [Test] // a rule about how a text is made takes no null for it
    [Arguments("email")]
    [Arguments("date")]
    [Arguments("image/gif")]
    public async Task ANullRow_OfAFormat_IsAProblem_UnlessTheFileTakesIt(string format)
    {
        await Breaks($"{{\"type\": \"array\", \"items\": {{\"type\": \"string\", \"format\": \"{format}\"}}}}", "[null]", "format", at: "v[0]");
        await Fits($"{{\"type\": \"array\", \"items\": {{\"type\": [\"string\", \"null\"], \"format\": \"{format}\"}}}}", "[null]");
    }

    [Test] // another object of the same value: what is added to the one's history isn't in the other's
    public async Task AValueHoldingAnotherType_HasItsOwnHistory()
    {
        var type = App.type.list["number"];
        global::app.type.item.@this one = type.Make(3, Ctx), prior = App.type.list["text"].Make("a", Ctx), later = App.type.list["text"].Make("b", Ctx);
        one.history.Add(prior);

        var other = one.Retype(type.Kinded("int"));
        one.history.Add(later);

        await Assert.That(other.history.list).IsEquivalentTo(new[] { prior });
        await Assert.That(other.Equals(one)).IsTrue();
        await Assert.That(ReferenceEquals(other, one)).IsFalse();
    }

    // a dict of a type it can't be of says so: made a plain dict, its values would be checked by nobody
    [Test]
    [Arguments("{name: \"dict\", kind: \"path\"}")]
    [Arguments("{name: \"dict\", kind: \"variable\"}", "variable")]
    [Arguments("{name: \"dict\", kind: \"pathh\"}", "pathh")]
    [Arguments("{name: \"dict\", kind: {name: \"path\"}}")]
    [Arguments("{name: \"dict\", kind: {name: \"pathh\"}}", "pathh")]
    [Arguments("{name: \"dict\", kind: {name: \"dict\", kind: \"path\"}}")]
    [Arguments("{name: \"dict\", kind: {name: \"list\", kind: \"path\"}}")]
    [Arguments("{name: \"list\", kind: {name: \"dict\", kind: \"path\"}}")]
    [Arguments("{name: \"list\", kind: {name: \"dict\", kind: {name: \"path\"}}}")]
    public async Task ADictOfATypeItCantBeOf_Stops_HoweverItIsWritten(string type, string word = "path")
    {
        var value = type.StartsWith("{name: \"list\"") ? "[{a: \"/a.txt\"}]" : "{a: \"/a.txt\"}";

        await Stops([$"variable.set(Name=%v%, Value={value}, Type={type})"], "a dict can't be of", word);
        await Stops([$"variable.set(Name=%t%, Value={type})", $"variable.set(Name=%v%, Value={value}, Type=%t%)"], "a dict can't be of", word);
    }

    [Test] // whatever the value was: a text of json, and an empty one, are made dicts too
    [Arguments("\"{\\\"a\\\": 1}\"")]
    [Arguments("\"\"")]
    public async Task ADictOfATypeItCantBeOf_Stops_MadeOfAText(string value)
        => await Stops([$"variable.set(Name=%v%, Value={value}, Type={{name: \"dict\", kind: \"path\"}})"], "a dict can't be of", "path");

    [Test] // what is in a dict is made by the walk: a dict it didn't make holds no schema
    public async Task ADictNobodyWalked_DoesntHoldTheSchema()
    {
        await Made("{n: \"1\"}", "{name: \"dict\", schema: {n: \"number\"}}");
        var type = (await Ctx.Variable.Get("form")).Peek().Type;
        var plain = App.type.list["dict"].Make(new Dictionary<string, object?> { ["n"] = "x" }, Ctx);

        await Assert.That(type.Schema).IsNotNull();
        await Assert.That(type.Make(plain, new global::app.data.@this("", context: Ctx))?.Type.Schema).IsNull();
    }
}
