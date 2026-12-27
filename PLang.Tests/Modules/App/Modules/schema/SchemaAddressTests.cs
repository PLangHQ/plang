using Type = global::app.type.@this;

namespace PLang.Tests.App.Modules.schema;

/// <summary>A kept value's type is read as the address of its schema: what it answers with no file opened, and what the
/// file it is opened from says of the value.</summary>
public class SchemaAddressTests : SchemaStoredTests
{
    // ── 26 (142, 143): opened for a value, it's that value's type ──

    private const string Card = """
        { "properties": { "holder": { "type": "string" },
                          "card": { "type": "object", "properties": { "number": { "type": "string" }, "note": { "type": "string" } } } },
          "required": ["card"] }
        """;

    private const string Iban = """{ "properties": { "iban": { "type": "string" } }, "required": ["iban"] }""";

    public static IEnumerable<(string place, string file)> Choices() =>
        from place in Places()
        from file in new[]
        {
            $$"""{ "type": "object", "properties": { "sum": { "type": "integer" } }, "anyOf": [ {{Card}}, {{Iban}} ] }""",
            $$"""{ "anyOf": [ { "type": "object", {{Card.TrimStart()[1..]}}, { "type": "object", {{Iban[1..]}} ] }""",
        }
        select (place, file);

    [Test]
    [MethodDataSource(nameof(Choices))]
    public async Task S526_AKeptOne_HasTheFieldsOfTheOptionItIs(string place, string file)
    {
        File("pay.schema.json", file);
        await Made("{card: {number: \"1\"}}", "pay.schema.json");

        await Kept(place);

        await ReadsEmpty("back.holder");
        await ReadsEmpty("back.card.note");
        await Stops(["output.write(Data=%back.iban%)"], "iban");
        await Succeeds("variable.set(Name=%back.card.note%, Value=\"a\")");
        await Is("back", "pay.schema.json", true);
        await Is("back", "pay", true);
        await Assert.That(await Text("back.card.note")).IsEqualTo("a");
        await ReadsEmpty("back.holder");
    }

    [Test] // the address inside is opened as the file says it, and the option asks more of it: the whole says whether it fits
    [MethodDataSource(nameof(Places))]
    public async Task S526_AWriteInsideAnObjectThatAnOptionSaysMoreOf_IsAskedOfTheOptionToo(string place)
    {
        File("to.schema.json", """
            { "type": "object", "properties": { "address": { "type": "object", "properties": { "street": { "type": "string" } } } },
              "anyOf": [ { "properties": { "vat": { "type": "string" }, "address": { "type": "object", "properties": { "street": { "type": "string", "maxLength": 3 } } } }, "required": ["vat"] },
                         { "properties": { "ssn": { "type": "string" } }, "required": ["ssn"] } ] }
            """);
        await Made("{vat: \"1\", address: {street: \"a\"}}", "to.schema.json");

        await Kept(place);

        await Succeeds("variable.set(Name=%back.address.street%, Value=\"abc\")");
        await Is("back", "to", true);
        await Stops(["variable.set(Name=%back.address.street%, Value=\"abcd\")"], "street");
        await Assert.That(await Text("back.address.street")).IsEqualTo("abc");
    }

    [Test] // the text in it was kept with an address too, and which part applies is asked of that text
    [MethodDataSource(nameof(Places))]
    public async Task S526_AFieldOfAPart_IsKnown_WhenWhatThePartAsksHasItsOwnRule(string place)
    {
        File("part.schema.json", """
            { "type": "object", "properties": { "k": { "type": "string", "maxLength": 2 } },
              "anyOf": [ { "properties": { "k": { "type": "string", "maxLength": 1 }, "x": { "type": "string" } } }, { "properties": { "y": { "type": "string" } } } ] }
            """);
        await Made("{k: \"1\"}", "part.schema.json");

        await Kept(place);
        await Assert.That(await Text("back.k")).IsEqualTo("1");

        await ReadsEmpty("back.x");
        await Stops(["output.write(Data=%back.y%)"], "y");
    }

    // ── 32 (148): given to what takes another type, it answers as one never kept, and never with a C# error ──

    private static readonly string[] Takers =
    [
        "variable.set(Name=%out%, Value=%it%, Type=\"list\")",
        "variable.set(Name=%out%, Value=%it%, Type=\"path\")",
        "variable.set(Name=%out%, Value=%it%, Type=\"image\")",
        "variable.set(Name=%out%, Value=%it%, Type=\"url\")",
        "variable.set(Name=%out%, Value=%it%, Type=\"file\")",
        "variable.set(Name=%out%, Value=%it%, Type=\"directory\")",
        "variable.set(Name=%out%, Value=%it%, Type=\"base64\")",
        "variable.set(Name=%out%, Value=%it%, Type=\"text\")",
        "variable.set(Name=%out%, Value=%it%, Type=\"dict\")",
        "variable.set(Name=%out%, Value=%it%, Type=\"number\")",
        "variable.set(Name=%out%, Value=%it%, Type={name: \"list\", kind: \"text\"})",
        "variable.set(Name=%out%, Value=[\"a\"], Type={name: \"list\", kind: \"text\"}) | list.add(ListName=%out%, Value=%it%)",
        "list.count(ListName=%it%)",
        "list.first(ListName=%it%)",
        "list.query(List=%it%, Query={order: {field: \"name\"}})",
        "loop.foreach(Collection=%it%, Item=%i%); variable.set(Name=%out%, Value=%i%)",
        "file.read(Path=%it%)",
        "file.exists(Path=%it%)",
    ];

    public static IEnumerable<(string place, string step)> Taken() => from place in Places() from step in Takers select (place, step);

    [Test]
    [MethodDataSource(nameof(Taken))]
    public async Task S532_GivenToWhatTakesAnotherType_ItAnswersAsOneNeverKept(string place, string step)
    {
        File("user.schema.json", """{ "type": "object", "properties": { "name": { "type": "string" }, "phone": { "type": "string" } } }""");
        await Made("{name: \"a\"}", "user.schema.json");
        var plain = await Run(step.Replace("%it%", "%form%").Split(" | "));

        await Kept(place);
        var kept = await Run(step.Replace("%it%", "%back%").Split(" | "));

        await Assert.That(kept.Success.ToString()).IsEqualTo(plain.Success.ToString()).Because($"{plain.Error?.Message} | {kept.Error?.Message}");
        await Assert.That(kept.Error?.Key).IsEqualTo(plain.Error?.Key).Because($"{plain.Error?.Message} | {kept.Error?.Message}");
        await Assert.That(kept.Error?.Message ?? "").DoesNotContain("before it is opened");
        await Assert.That(kept.Error?.Message ?? "").DoesNotContain("InvalidOperation");
    }

    // ── what is inside a kept value answers as it does in one never kept, the first thing done with it ──

    private const string Rows = """
        "b": { "type": "string" }, "a": { "type": "object", "properties": { "q": { "type": "string" } } },
        "rows": { "type": "array", "items": { "type": "object", "properties": { "q": { "type": "string" }, "p": { "type": "string" } } } }
        """;
    private const string Asks = """
        { "properties": { "a": { "type": "object", "properties": { "q": { "type": "string", "maxLength": 2 } } },
                          "rows": { "type": "array", "items": { "type": "object", "properties": { "p": { "type": "string", "maxLength": 2 } } } } } }
        """;

    private static readonly string[] Changes =
    [
        "list.add(ListName=%it.rows%, Value={q: \"z\"})",
        "list.add(ListName=%it.rows%, Value={p: \"long\"})",
        "list.reverse(ListName=%it.rows%)",
        "list.remove(ListName=%it.rows%, Value={q: \"a\"})",
        "variable.set(Name=%it.a.q%, Value=\"long\")",
        "variable.set(Name=%it.a.q%, Value=\"ok\")",
        "variable.set(Name=%it.rows[0].p%, Value=\"long\")",
        "variable.set(Name=%it.rows[1].p%, Value=\"ok\")",
        "variable.set(Name=%x%, Value=%it.a%) | variable.set(Name=%x.q%, Value=\"long\")",
        "variable.set(Name=%x%, Value=%it.rows%) | list.add(ListName=%x%, Value={p: \"long\"})",
        "loop.foreach(Collection=%it.rows%, Item=%i%); variable.set(Name=%i.p%, Value=\"long\")",
    ];

    public static IEnumerable<(string place, string file, string step)> Inside() =>
        from place in Places()
        from file in new[]
        {
            $$"""{ "type": "object", "properties": { {{Rows}} } }""",
            $$"""{ "type": "object", "properties": { {{Rows}} }, "if": { "properties": { "b": { "const": "1" } } }, "then": {{Asks}} }""",
            $$"""{ "type": "object", "properties": { {{Rows}} }, "if": { "properties": { "b": { "const": "2" } } }, "else": {{Asks}} }""",
            $$"""{ "type": "object", "properties": { {{Rows}} }, "anyOf": [ {{Asks}}, { "properties": { "c": { "type": "string" } }, "required": ["c"] } ] }""",
            $$"""{ "type": "object", "properties": { {{Rows}} }, "allOf": [ {{Asks}} ] }""",
        }
        from step in Changes
        select (place, file, step);

    [Test]
    [MethodDataSource(nameof(Inside))]
    public async Task S533_AChangeInsideAKeptValue_IsAsInOneNeverKept(string place, string file, string step)
    {
        File("in.schema.json", file);
        await Made("{b: \"1\", a: {q: \"a\"}, rows: [{q: \"a\"}, {q: \"a\"}, {q: \"b\"}]}", "in.schema.json");
        await Kept(place);
        var kept = await Run(step.Replace("%it.", "%back.").Split(" | "));
        var left = await Text("back.rows") + await Text("back.a");

        // made again: the snapshot's %form% is a kept one too
        await Made("{b: \"1\", a: {q: \"a\"}, rows: [{q: \"a\"}, {q: \"a\"}, {q: \"b\"}]}", "in.schema.json");
        var plain = await Run(step.Replace("%it.", "%form.").Split(" | "));

        await Assert.That(kept.Success.ToString()).IsEqualTo(plain.Success.ToString()).Because($"{plain.Error?.Message} | {kept.Error?.Message}");
        await Assert.That(kept.Error?.Message).IsEqualTo(plain.Error?.Message?.Replace("%form", "%back"));
        await Assert.That(left).IsEqualTo(await Text("form.rows") + await Text("form.a"));
        await Is("back", "in", true);
    }

    [Test] // by itself it is what the file says at its place; the form asks when it's written into one again
    [MethodDataSource(nameof(Places))]
    public async Task S533_TakenOut_AndKeptByItself_ItIsWhatTheFileSaysThere(string place)
    {
        File("in.schema.json", $$"""{ "type": "object", "properties": { {{Rows}} }, "if": { "properties": { "b": { "const": "1" } } }, "then": {{Asks}} }""");
        await Made("{b: \"1\", a: {q: \"a\"}}", "in.schema.json");
        await Kept(place);
        await Succeeds("variable.set(Name=%form%, Value=%back.a%)");

        await Kept(place);

        await Succeeds("variable.set(Name=%back.q%, Value=\"long\")");
        await Assert.That(await Text("back.q")).IsEqualTo("long");
        await Stops(["variable.set(Name=%back.nope%, Value=\"a\")"], "nope");
        await Made("{b: \"1\", a: {q: \"a\"}}", "in.schema.json");
        await Succeeds("variable.set(Name=%form.a%, Value=%back%)");
        await Stops(["variable.set(Name=%form%, Value=%form%, Type=\"in.schema.json\")"], "a.q");
    }

    private const string Then = $$"""
        { "type": "object", "properties": { {{Rows}} }, "if": { "properties": { "b": { "const": "1" } } }, "then": {{Asks}} }
        """;

    // the type `path` is opened to
    private async Task<Type> Opened(string path)
    {
        var item = await (await Read(path)).Value();
        return await item!.Type.Schema!.Open(item, new global::app.type.schema.make.@this(Ctx));
    }

    [Test] // each settling puts a new type together
    [MethodDataSource(nameof(Places))]
    public async Task S529_WhichPartsApply_IsSettledOnce_WhoeverAsks(string place)
    {
        File("in.schema.json", Then);
        await Made("{b: \"1\", a: {q: \"a\"}, rows: [{q: \"a\"}, {q: \"b\"}]}", "in.schema.json");
        await Kept(place);

        var whole = await Opened("back");

        await Assert.That(ReferenceEquals(await Opened("back"), whole)).IsTrue();
        await ReadsEmpty("back.rows[0].p");
        await Assert.That(ReferenceEquals(await Opened("back"), whole)).IsTrue();
        await Assert.That(ReferenceEquals(await Opened("back.a"), await Opened("back.a"))).IsTrue();
    }

    [Test]
    public async Task S529_WhatWasTakenOut_LetsGoOfTheWhole_OnceItIsOpened()
    {
        File("in.schema.json", Then);
        await Made("{b: \"1\", a: {q: \"a\"}}", "in.schema.json");
        var (address, whole) = await Held();
        await Succeeds("variable.set(Name=%form%, Value=0)");

        for (var at = 0; at < 40 && whole.IsAlive; at++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(50);
        }

        await Assert.That(whole.IsAlive).IsFalse();
        await Assert.That((await address.Open(Ctx)).Field("a")).IsNotNull();
    }

    // the address of a kept value that was asked, and the value it had, which nothing else here holds
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private async Task<(global::app.type.schema.@this address, WeakReference whole)> Held()
    {
        var slice = await global::app.type.item.wire.@this.Of((await Read("form")).Peek(), global::app.View.Store, Ctx);
        var address = new global::app.type.schema.address.value.@this(App.type.list.schema.Address("/in.schema.json", null, Ctx), slice);
        await address.Open(Ctx);
        return (address, new(slice));
    }

    // ── 33 (152): a row nobody has read knows what it is in, also after the list was changed ──

    public static IEnumerable<(string place, string change)> BesideARow() =>
        from place in Places()
        from change in new[]
        {
            "variable.set(Name=%x%, Value=1)",
            "list.add(ListName=%back.rows%, Value={q: \"c\"})",
            "list.reverse(ListName=%back.rows%)",
            "variable.set(Name=%back.rows[0].q%, Value=\"d\")",
            "variable.set(Name=%back.rows[0]%, Value={q: \"d\"})",
        }
        select (place, change);

    [Test]
    [MethodDataSource(nameof(BesideARow))]
    public async Task S533_ARowNobodyRead_KnowsWhatItIsIn_AfterTheListIsChanged(string place, string change)
    {
        // only the `then` gives a row `extra`, and says how long its `p` may be
        File("in.schema.json", $$"""
            { "type": "object", "properties": { {{Rows}} }, "if": { "properties": { "b": { "const": "1" } } },
              "then": { "properties": { "rows": { "type": "array", "items": { "type": "object",
                "properties": { "p": { "type": "string", "maxLength": 2 }, "extra": { "type": "string" } } } } } } }
            """);
        await Made("{b: \"1\", rows: [{q: \"a\"}, {q: \"b\"}, {q: \"c\"}]}", "in.schema.json");
        await Kept(place);

        await Succeeds(change);

        await ReadsEmpty("back.rows[1].extra");
        await Stops(["output.write(Data=%back.rows[1].nope%)"], "nope");
        await Stops(["variable.set(Name=%back.rows[1].p%, Value=\"long\")"], "p");
    }

    [Test] // a list of a file's, which has no schema of its own, and one whose file says a list, with parts
    [Arguments("{name: \"list\", kind: \"row.schema.json\"}")]
    [Arguments("\"rows.schema.json\"")]
    public async Task S529_ARowTakenOut_AndNeverAskedItsType_DoesNotHoldTheList(string type)
    {
        File("row.schema.json", """{ "type": "object", "properties": { "q": { "type": "string" } } }""");
        File("rows.schema.json", """
            { "type": "array", "items": { "$ref": "row.schema.json" }, "if": { "minItems": 2 },
              "then": { "items": { "properties": { "extra": { "type": "string" } } } } }
            """);
        await Succeeds($"variable.set(Name=%form%, Value=[{{q: \"a\"}}, {{q: \"b\"}}], Type={type})");
        await Kept(Places().First());

        var (row, list) = await TakenOut();
        await Succeeds("variable.set(Name=%back%, Value=0)", "variable.set(Name=%form%, Value=0)");
        for (var at = 0; at < 40 && list.IsAlive; at++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(50);
        }

        await Assert.That(list.IsAlive).IsFalse();
        await Assert.That(row.Type.IsShaped).IsTrue();
    }

    // a row of the kept list, read, and the list it is of, which nothing else here holds
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private async Task<(global::app.type.item.@this row, WeakReference list)> TakenOut()
        => ((await (await Read("back[0]")).Value())!, new((await (await Read("back")).Value())!));

    // ── 39 (158): a text in a list or a dict is the text that was sent, whatever its characters look like ──

    private static readonly string[] Texts =
    [
        "a", "", " ", "5", "true", "null", "{}", "[1]", "{", "\"", "say \"hi\" \\ þæö", "a\nb",
        """{"type":{"name":"text"},"value":"OTHER"}""",
        """{"@schema":"data","type":{"name":"text"},"value":"OTHER"}""",
        """{"type":{"name":"dict","schema":"/other.schema.json"},"value":{}}""",
    ];

    public static IEnumerable<(string place, string row, bool isDict)> OfText() =>
        from place in Places()
        from row in new[]
        {
            """{ "type": "string", "maxLength": 200 }""",
            """{ "type": "string", "pattern": "^" }""",
            """{ "anyOf": [ { "type": "string", "maxLength": 200 }, { "type": "integer" } ] }""",
            """{ "anyOf": [ { "type": "object", "properties": { "a": { "type": "string" } } }, { "type": "string", "maxLength": 200 } ] }""",
        }
        from isDict in new[] { false, true }
        select (place, row, isDict);

    [Test]
    [MethodDataSource(nameof(OfText))]
    public async Task S539_ATextInAKeptListOrDict_IsWhatWasSent(string place, string row, bool isDict)
    {
        File("other.schema.json", """{ "type": "object", "properties": { "a": { "type": "string" } } }""");
        File("texts.schema.json", isDict ? $$"""{ "type": "object", "additionalProperties": {{row}} }""" : $$"""{ "type": "array", "items": {{row}} }""");
        var sent = isDict
            ? System.Text.Json.JsonSerializer.Serialize(Texts.Select((text, at) => (text, at)).ToDictionary(one => $"k{one.at}", one => one.text))
            : System.Text.Json.JsonSerializer.Serialize(Texts);
        await Ctx.Variable.Set("big", sent);
        await Succeeds(Make("%big%", "texts.schema.json"));

        await Kept(place);

        for (var at = 0; at < Texts.Length; at++)
        {
            var path = isDict ? $"back.k{at}" : $"back[{at}]";
            var read = await Read(path);
            var value = await read.Value();
            await Assert.That(read.Error?.Message).IsNull().Because($"{Texts[at]} at {path}");
            await Assert.That(value).IsTypeOf<global::app.type.item.text.@this>().Because($"{Texts[at]} at {path}");
            await Assert.That(value!.ToString()).IsEqualTo(Texts[at]);
        }
    }

    // ── 37 (158): what a field of a kept value has of it is the characters, and nothing once it was asked ──

    [Test]
    public async Task S537_AFieldOfAKeptForm_DoesNotHoldTheForm()
    {
        File("in.schema.json", Then);
        await Made("{b: \"1\", a: {q: \"a\"}, rows: [{q: \"a\"}]}", "in.schema.json");
        await Kept(Places().First());

        var field = (await (await Read("back.a")).Value())!;

        await Assert.That(field.Type.IsShaped).IsTrue();
        await Assert.That(Reached(field).OfType<global::app.type.item.dict.@this>().Any(dict => dict.Has("rows"))).IsFalse();    }

    // what `start` holds, through the functions it holds too
    private static List<object> Reached(object start)
    {
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance) { start };
        var queue = new Queue<object>([start]);
        while (queue.TryDequeue(out var at))
        {
            if (at is string or System.Type or global::app.@this or global::app.type.list.@this or global::app.actor.context.@this or System.Reflection.MemberInfo) continue;
            for (var type = at.GetType(); type != null; type = type.BaseType)
                foreach (var field in type.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly))
                    if (!field.FieldType.IsValueType && !field.FieldType.IsPointer && field.GetValue(at) is { } value && seen.Add(value)) queue.Enqueue(value);
        }
        return [.. seen];
    }

    // ── 3 (148, 152): a list or a dict of one type, with no file, is of that type after it is kept ──

    public static IEnumerable<(string place, string type, string value, string step)> OfOneType() =>
        from place in Places()
        from one in new[]
        {
            ("{name: \"list\", kind: \"number\"}", "[1, 2]", "list.add(ListName=%V%, Value=\"x\")"),
            ("{name: \"list\", kind: \"text\"}", "[\"a\"]", "list.add(ListName=%V%, Value={a: 1})"),
            ("{name: \"list\", kind: \"dict\"}", "[{a: 1}]", "list.add(ListName=%V%, Value=5)"),
            ("{name: \"dict\", kind: \"number\"}", "{a: 1}", "variable.set(Name=%V.b%, Value=\"x\")"),
            ("{name: \"dict\", kind: {name: \"list\", kind: \"number\"}}", "{a: [1]}", "variable.set(Name=%V.b%, Value=\"x\")"),
            ("{name: \"list\", kind: {name: \"list\", kind: \"number\"}}", "[[1], [2]]", "list.add(ListName=%V%, Value=\"x\")"),
            ("{name: \"list\", kind: {name: \"list\", kind: \"number\"}}", "[[1], [2]]", "list.add(ListName=%V%, Value=[\"x\"])"),
        }
        select (place, one.Item1, one.Item2, one.Item3);

    [Test]
    [MethodDataSource(nameof(OfOneType))]
    public async Task S503_AListOrADictOfOneType_IsOfItAfterItIsKept(string place, string type, string value, string step)
    {
        await Succeeds($"variable.set(Name=%form%, Value={value}, Type={type})");
        await Kept(place);
        await Succeeds($"variable.set(Name=%form%, Value={value}, Type={type})");

        await Assert.That(await Answers("back")).IsEqualTo(await Answers("form"));

        // its type, what a wrong row or field answers, and what is there after it
        async Task<string> Answers(string name)
        {
            var before = await Type(name);
            var written = await Run(step.Replace("%V", "%" + name));
            var read = await Run($"output.write(Data=%{name}%)");
            return $"{before}; {written.Success} {written.Error?.Message}; {read.Success} {read.Error?.Message}; {await Type(name)}".Replace(name, "it");
        }
    }

    // ── 8w (148): a file that says no field itself ──

    [Test] // written so, the `then` doesn't apply, and nothing else says what `n` is
    public async Task S308w_AThenThatDoesNotApply_TakesAny()
    {
        File("then.schema.json", """
            { "type": "object", "if": { "properties": { "n": { "const": 1 } }, "required": ["n"] }, "then": { "properties": { "n": { "type": "integer" } } } }
            """);
        await Made("{n: 1}", "then.schema.json");

        await Succeeds("variable.set(Name=%form.n%, Value=\"x\")");
    }

    // ── 27 (142): a `$defs` type that a `then` says more of ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S527_ANamedOneThatAThenSaysMoreOf_KeepsItsName_AndWhatItSays(string place)
    {
        File("sale.schema.json", """
            { "type": "object", "properties": { "big": { "type": "boolean" }, "payment": { "$ref": "#/$defs/bank" } },
              "if": { "properties": { "big": { "const": true } }, "required": ["big"] },
              "then": { "properties": { "payment": { "type": "object", "properties": { "extra": { "type": "string" } } } } },
              "$defs": { "bank": { "type": "object", "properties": { "iban": { "type": "string" } } } } }
            """);
        await Made("{big: true, payment: {iban: \"I\"}}", "sale.schema.json");

        await Kept(place);

        await IsBank("back.payment");
        await Succeeds("variable.set(Name=%form%, Value=%back.payment%)");
        await Kept(place);
        await IsBank("back");

        async Task IsBank(string path)
        {
            await Assert.That(await Type(path)).IsEqualTo("bank");
            await Is(path, "bank", true);
            await ReadsEmpty(path + ".extra");
        }
    }

    // ── 28 (142): no file is opened for a word of plang's own ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S528_AWordOfPlangs_OpensNoFile(string place)
    {
        await Made($"{{{Sent}}}");

        await Kept(place, between: () => System.IO.File.Delete(At("createUser.schema.json")));

        await Is("back", "number", false);
        await Is("back", "list", false);
        await Is("back", "text", false);
        await Is("back", "dict", true);
    }

    // ── 29 (142): in memory it keeps the fields it was opened with ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S529_TheFileChangedSinceItWasOpened_AnswersAsBefore(string place)
    {
        await Made($"{{{Sent}}}");
        await Kept(place);
        await ReadsEmpty("back.phone");

        File("createUser.schema.json", User.Replace("\"phone\": { \"type\": \"string\" },", ""));

        await ReadsEmpty("back.phone");
    }

    [Test] // an error isn't kept: the file is there when it's asked again
    public async Task S529_TheFileThatWasGone_IsOpenedWhenItsBack()
    {
        await Made($"{{{Sent}}}");
        await Kept(Places().First(), between: () => System.IO.File.Delete(At("createUser.schema.json")));
        await Stops(["output.write(Data=%back.phone%)"], "createUser.schema.json");

        File("createUser.schema.json", User);

        await ReadsEmpty("back.phone");
    }

    // ── what plang's own code may not ask of an address ──

    [Test]
    public async Task AnAddress_AnswersForItself_AndNothingOfItsFile()
    {
        await Made($"{{{Sent}}}");
        await Kept(Places().First());
        Type type = (await (await Ctx.Variable.Get("back")).Value())!.Type;
        var address = type.Schema!;

        await Assert.That(address.IsAddress).IsTrue();
        await Assert.That(address.Is("createUser")).IsTrue();
        await Assert.That(type.Is(type)).IsTrue();
        await Assert.That(() => address.Property).Throws<System.InvalidOperationException>();
        await Assert.That(() => address.Rule).Throws<System.InvalidOperationException>();
        await Assert.That(() => address.Nullable).Throws<System.InvalidOperationException>();
        await Assert.That(() => address.Is("person")).Throws<System.InvalidOperationException>();
    }
}
