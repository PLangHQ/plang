namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, row 45m (decision 36): what <c>as</c> gives for values that are not dicts or lists. With no
/// schema.</summary>
public class SchemaAsTests : SchemaFixture
{
    // the png's signature and length field: 12 bytes, told apart from its placeholder "[12 bytes]"
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];

    public SchemaAsTests()
    {
        System.IO.File.WriteAllBytes(At("photo.png"), Png);
        File("a.txt", "in a");
        File("orders.csv", "total\n4471\n");
        File("folder/in.txt", "in");
    }

    private const string Read = "file.read(Path=\"/photo.png\"); variable.set(Name=%photo%, Value=%!data%)";

    // ── an image has no text ──

    [Test]
    [Arguments(Read, null)]                                                             // not yet read
    [Arguments(Read, "file.save(Path=\"/first.png\", Value=%photo%)")]                  // read
    [Arguments("variable.set(Name=%photo%, Value=\"/photo.png\", Type=\"image\")", null)]
    public async Task S45m_AnImageAsText_Stops_AndStaysTheImage(string make, string? read)
    {
        await Succeeds(make);
        if (read != null) await Succeeds(read);

        await Stops(["variable.set(Name=%photo%, Value=%photo%, Type=\"text\")"], "image", "text");

        await Assert.That(await Type("photo")).StartsWith("image");
        await Succeeds("file.save(Path=\"/copy.png\", Value=%photo%)");
        await Assert.That(System.IO.File.ReadAllBytes(At("copy.png"))).IsEquivalentTo(Png);
    }

    // ── 45o: a variable set to itself as a schema, as `validate %data% as …` is (39) ──

    private const string Data = "data.schema.json";

    private void DataSchema() => File(Data, """
        { "type": "object",
          "properties": { "name": { "type": "string" }, "age": { "type": "integer" },
                          "country": { "type": "string", "default": "IS" } },
          "required": ["name"] }
        """);

    private const string Validate = "variable.set(Name=%data%, Value=%data%, Type=\"data.schema.json\")";

    [Test]
    public async Task S45o_AVariableSetToItselfAsASchema_IsTheType_ItsFieldsMade()
    {
        DataSchema();

        await Succeeds("variable.set(Name=%data%, Value={name: \"a\", age: \"30\"})", Validate);

        await Assert.That(await Type("data")).IsEqualTo("data");
        await Assert.That(await Type("data.age")).StartsWith("number");
        await Assert.That(await Text("data.country")).IsEqualTo("IS");
    }

    [Test] // the error handler reads what was sent, and the problems
    public async Task S45o_OneThatDoesntFit_Stops_AndHoldsWhatWasSent()
    {
        DataSchema();

        await Succeeds("variable.set(Name=%data%, Value={age: \"abc-7731\", extra: \"e\"})",
            Validate + "; on.error(Recovery=[variable.set(Name=%key%, Value=%!error.Key%), "
            + "variable.set(Name=%problems%, Value=%!error.validation.list%), variable.set(Name=%inHandler%, Value=%data.age%), "
            + "variable.set(Name=%typeInHandler%, Value=%data!type%)])");

        await Assert.That(await Text("key")).IsEqualTo("ValidationError");
        await HasProblem("name", "required");
        await HasProblem("age", "type");
        await Assert.That(await Text("inHandler")).IsEqualTo("abc-7731");
        await Assert.That(await Text("typeInHandler")).IsEqualTo("dict");
        // and after it: as it was, nothing filled in and nothing left out
        await Assert.That(await Text("data.age")).IsEqualTo("abc-7731");
        await Assert.That(await Text("data.extra")).IsEqualTo("e");
        await Assert.That(await Text("data.count")).IsEqualTo("2");
    }

    // ── 45n: its bytes as text are `as base64`, and the refusal says so ──

    [Test]
    [Arguments(Read, null)]
    [Arguments(Read, "file.save(Path=\"/first.png\", Value=%photo%)")]
    [Arguments("variable.set(Name=%photo%, Value=\"/photo.png\", Type=\"image\")", null)]
    public async Task S45n_AnImageAsBase64_IsItsBytes(string make, string? read)
    {
        await Succeeds(make);
        if (read != null) await Succeeds(read);

        await Succeeds("variable.set(Name=%b%, Value=%photo%, Type=\"base64\")");

        await Assert.That(await Type("b")).IsEqualTo("base64");
        Listen();
        await Succeeds("output.write(Data=%b%)");
        await Assert.That(Output.Trim()).IsEqualTo(Convert.ToBase64String(Png));
    }

    [Test]
    [Arguments(Read)]
    [Arguments("variable.set(Name=%photo%, Value=\"/photo.png\", Type=\"image\")")]
    public async Task S45n_AnImageAsText_SaysAsBase64(string make)
    {
        await Succeeds(make);

        await Stops(["variable.set(Name=%x%, Value=%photo%, Type=\"text\")"], "as base64");
    }

    // ── a path, a directory and a table have one ──

    [Test]
    [Arguments("variable.set(Name=%v%, Value=\"/a.txt\", Type=\"path\")", "a.txt")]
    [Arguments("file.read(Path=\"/folder\"); variable.set(Name=%v%, Value=%!data%)", "folder")]
    [Arguments("file.read(Path=\"/orders.csv\"); variable.set(Name=%v%, Value=%!data%)", "4471")]
    public async Task S45m_APathADirectoryOrATable_AsText_IsWhereItIsOrItsRows(string make, string holds)
    {
        await Succeeds(make, "variable.set(Name=%t%, Value=%v%, Type=\"text\")");

        await Assert.That(await Type("t")).IsEqualTo("text");
        await Assert.That(await Text("t")).Contains(holds);
    }

    // ── and a type it isn't stops (21, for every value) ──

    [Test]
    [Arguments("variable.set(Name=%v%, Value=\"/photo.png\", Type=\"path\")", "image", "path")]
    [Arguments("file.read(Path=\"/orders.csv\"); variable.set(Name=%v%, Value=%!data%)", "list", "table")]
    [Arguments("file.read(Path=\"/folder\"); variable.set(Name=%v%, Value=%!data%)", "file", "directory")]
    public async Task S45m_AsATypeItIsnt_Stops_NamingBoth(string make, string type, string held)
    {
        await Succeeds(make);

        await Stops([$"variable.set(Name=%x%, Value=%v%, Type=\"{type}\")"], type, held);

        await Assert.That(await IsSet("x")).IsFalse();
    }
}
