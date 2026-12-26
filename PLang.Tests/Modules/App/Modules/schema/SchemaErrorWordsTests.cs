using PLang.Tests.App.Modules.builder;

namespace PLang.Tests.App.Modules.schema;

/// <summary>schema test.md stage 8, row 19 (189), at the run: which fields the error of a name a schema lacks lists.
/// A plain dict's names are never listed.</summary>
public class SchemaErrorWordsTests : SchemaFixture
{
    private async Task<string> Said(string set)
    {
        await Ctx.Variable.Set("request", new Dictionary<string, object?>());
        await Succeeds(set);
        var result = await Run("output.write(Data=%form.phnoe%)");
        return result.Error?.Message ?? "";
    }

    [Test]
    [Arguments(3, 3, null)]
    [Arguments(60, 20, "40 more")]
    public async Task S819_TheRunsErrorListsTheFields(int fields, int listed, string? rest)
    {
        File("wide.schema.json", SchemaBuildTests.Wide(fields));

        var said = await Said("variable.set(Name=%form%, Value=%request%, Type=\"wide.schema.json\")");

        await SchemaBuildTests.Lists(said, listed, rest);
    }

    [Test]
    public async Task S819_APlainDictsNames_AreNeverListed()
    {
        var said = await Said("variable.set(Name=%form%, Value={alpha: \"1\", bravo: \"2\"})");

        // the read stops and says which name; without an error there would be nothing to list
        await Assert.That(said).Contains("phnoe").And.DoesNotContain("alpha").And.DoesNotContain("bravo");
    }
}
