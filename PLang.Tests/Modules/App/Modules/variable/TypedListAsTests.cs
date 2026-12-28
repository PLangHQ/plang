namespace PLang.Tests.App.Modules.variable;

/// <summary>
/// A step's <c>as list of</c> a type whose rows are made only for a type (163): a kind, or a type no json value is born
/// as. A row is what the same <c>as</c> makes of it alone, and one that <c>as</c> refuses alone is refused in the list
/// with the same words.
/// </summary>
public class TypedListAsTests : schema.SchemaFixture
{
    // what is put in the store is read back by the test's other app, so the two open one store, as one test's apps do
    [Before(Test)]
    public Task OneTestsApp() => AsOneTest();

    // the type as `as` writes it, its name and kind, a row in its form, and one that is no such value
    private static readonly (string name, string? kind, string right, string wrong)[] Rows =
    [
        ("duration", "iso", "\"PT30S\"", "\"30s\""),
        ("duration", "short", "\"30s\"", "\"soon\""),
        ("size", "iec", "\"5KiB\"", "\"many\""),
        ("size", "si", "\"5kB\"", "\"many\""),
        ("datetime", null, "\"2026-01-02T03:04:05Z\"", "\"tomorrow\""),
        ("date", null, "\"2026-01-02\"", "\"tomorrow\""),
        ("time", null, "\"03:04:05\"", "\"noon\""),
        ("guid", null, "\"6f9619ff-8b86-d011-b42d-00c04fc964ff\"", "\"six\""),
        ("culture", null, "\"is-IS\"", "\"no such culture at all\""),
        ("tag", null, "\"urgent\"", "\"   \""),
        ("number", "int", "5", "\"two\""),
        ("number", "decimal", "3.1", "\"two\""),
    ];

    private static string One((string name, string? kind, string right, string wrong) row)
        => row.kind == null ? $"{{name: \"{row.name}\"}}" : $"{{name: \"{row.name}\", kind: \"{row.kind}\"}}";

    private static string ListOf((string name, string? kind, string right, string wrong) row)
        => row.kind == null
            ? $"{{name: \"list\", kind: \"{row.name}\"}}"
            : $"{{name: \"list\", kind: {{name: \"{row.name}\", kind: \"{row.kind}\"}}}}";

    public static IEnumerable<(string type, string place)> Asked() =>
        from row in Rows
        from place in new[] { "at once", Store, Snapshot }
        select (row.kind == null ? row.name : row.name + "/" + row.kind, place);

    private static (string name, string? kind, string right, string wrong) Row(string type)
        => Rows.Single(row => type == (row.kind == null ? row.name : row.name + "/" + row.kind));

    private async Task Read_(string place)
    {
        if (place == "at once") await Succeeds("variable.set(Name=%back%, Value=%form%)");
        else await Kept(place);
    }

    [Test]
    [MethodDataSource(nameof(Asked))]
    public async Task ARowInItsForm_IsWhatTheSameAsMakesOfItAlone(string type, string place)
    {
        var row = Row(type);
        await Succeeds($"variable.set(Name=%one%, Value={row.right}, Type={One(row)})");
        var (value, of) = (await Text("one"), await Type("one"));
        await Assert.That(value).IsNotNull();

        await Succeeds($"variable.set(Name=%form%, Value=[{row.right}], Type={ListOf(row)})");
        await Read_(place);

        await Assert.That(await Text("back[0]")).IsEqualTo(value);
        await Assert.That(await Type("back[0]")).IsEqualTo(of);
        // the list's type says what its rows are, and their kind; its one-line word shows only the first
        await Assert.That(await Text("back!type.kind")).IsEqualTo(row.name);
        if (row.kind != null) await Assert.That(await Text("back!type.kind.kind")).IsEqualTo(row.kind);
    }

    // not after the store: a kept list with such a row doesn't read back ("Data hash does not match signed hash"). The
    // set would have to refuse, or the save, which is older and wider than typed lists
    public static IEnumerable<(string type, string place)> AskedOfAWrongRow() => Asked().Where(asked => asked.place != Store);

    [Test]
    [MethodDataSource(nameof(AskedOfAWrongRow))]
    public async Task ARowThatIsNoSuchValue_IsRefused_WithTheWordsOfTheSameAs(string type, string place)
    {
        var row = Row(type);
        var alone = await Run($"variable.set(Name=%one%, Value={row.wrong}, Type={One(row)})");
        await Assert.That(alone.Success).IsFalse().Because($"{row.wrong} is no {type}");

        // at the set, or where the row is first used
        var result = await Run($"variable.set(Name=%form%, Value=[{row.wrong}], Type={ListOf(row)})");
        if (result.Success)
        {
            await Read_(place);
            result = await Run("variable.set(Name=%used%, Value=\"<%back[0]%>\")");
        }

        await Assert.That(result.Success).IsFalse().Because($"{row.wrong} is no {type}");
        await Assert.That(result.Error!.Message).Contains(alone.Error!.Message);
    }
}
