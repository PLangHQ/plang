namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 2, what rows 1 and 4 ask that the other files don't: every word of the table that is taken,
/// and one that isn't.</summary>
public class SchemaWordListTests : SchemaRuleFixture
{
    // ── 1 ──

    [Test]
    public async Task S201_OneOf_WithNoneThatFits_IsAProblem()
        => await Breaks("{\"oneOf\": [{\"type\": \"number\"}, {\"type\": \"string\"}]}", "{a: 1}", "oneOf");

    [Test]
    public async Task S201_ABoolean_ThatFits_IsMade()
    {
        await Fits("{\"type\": \"boolean\"}", "\"true\"");

        await Assert.That(await Type("form.v")).IsEqualTo("bool");
    }

    [Test]
    public async Task S201_ABoolean_ThatDoesnt_IsAProblem()
        => await Breaks("{\"type\": \"boolean\"}", "\"sent-7731\"", "type", sent: ["sent-7731"]);

    [Test] // every other word is refused, never passed over
    [Arguments("{\"type\": \"array\", \"contains\": {\"type\": \"integer\"}}", "contains")]
    [Arguments("{\"type\": \"array\", \"prefixItems\": [{\"type\": \"integer\"}]}", "prefixItems")]
    [Arguments("{\"type\": \"object\", \"patternProperties\": {\"^a\": {\"type\": \"integer\"}}}", "patternProperties")]
    [Arguments("{\"type\": \"string\", \"minLenght\": 1}", "minLenght")]
    public async Task S201_AnyOtherWord_IsAnErrorInTheFile(string field, string word)
        => await FileRefused(field, Rule, word);

    // ── 4 ──

    [Test]
    [Arguments("sensitive", "sensitive")]
    [Arguments("text/md", "text<md>")]
    public async Task S204_AContentTypeOrSensitive_MakesItsType(string format, string type)
    {
        await Fits($"{{\"type\": \"string\", \"format\": \"{format}\"}}", "\"# title\"");

        await Assert.That(await Type("form.v")).IsEqualTo(type);
    }
}
