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
