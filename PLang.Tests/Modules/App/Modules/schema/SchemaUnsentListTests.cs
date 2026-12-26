namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, row 28c (decision 57): a list action on a list field that wasn't sent answers as on a
/// variable set to empty, and says it is empty.</summary>
public class SchemaUnsentListTests : SchemaFixture
{
    [Test]
    [Arguments("list.count(ListName={0})")]
    [Arguments("list.first(ListName={0})")]
    [Arguments("list.join(ListName={0}, Separator=\",\")")]
    [Arguments("list.contains(ListName={0}, Value=\"x\")")]
    public async Task S28c_AListActionOnAFieldNotSent_AnswersAsOnAnEmptyVariable(string action)
    {
        File("tagged.schema.json", """{ "type": "object", "properties": { "name": { "type": "string" }, "tags": { "type": "array", "items": { "type": "string" } } } }""");
        await Made("{name: \"a\"}", "tagged.schema.json");
        await Succeeds("variable.set(Name=%none%, Value=null)");

        var empty = await Run(string.Format(action, "%none%") + "; variable.set(Name=%of%, Value=%!data%)");
        var unsent = await Run(string.Format(action, "%form.tags%") + "; variable.set(Name=%field%, Value=%!data%)");

        await Assert.That(unsent.Success).IsEqualTo(empty.Success).Because($"empty: {Why(empty)} / field: {Why(unsent)}");
        if (empty.Success)
            await Assert.That(await Text("field")).IsEqualTo(await Text("of"));
        else
        {
            await Assert.That(unsent.Error!.Key).IsEqualTo(empty.Error!.Key);
            await Assert.That(unsent.Error.Message).Contains("empty");
        }
    }
}
