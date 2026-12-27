namespace PLang.Tests.App.Modules.schema;

/// <summary>schema test.md row 40 (f) (234), at the run: on a list a name that the list itself hasn't is the first row's
/// field, in brackets as in dots. The build agrees with this in <c>SchemaBuildTests</c> S840.</summary>
public class SchemaRowNameTests : SchemaFixture
{
    [Test]
    [Arguments("%form.rows[\"address\"].city%")]
    [Arguments("%form.rows.address.city%")]
    [Arguments("%form.rows.0.address.city%")]   // a number after a dot is the row too
    public async Task S840_TheFirstRowsField_IsReadByItsName(string path)
    {
        File("rows.schema.json", """
            {"type":"object","properties":{"rows":{"type":"array","items":{"type":"object",
              "properties":{"address":{"type":"object","properties":{"city":{"type":"string"}}}}}}}}
            """);
        await Ctx.Variable.Set("request", """{"rows":[{"address":{"city":"Akureyri"}},{"address":{"city":"Selfoss"}}]}""");
        Listen();

        await Succeeds("variable.set(Name=%form%, Value=%request%, Type=\"rows.schema.json\")", $"output.write(Data={path})");

        await Assert.That(Output).Contains("Akureyri").And.DoesNotContain("Selfoss");
    }
}
