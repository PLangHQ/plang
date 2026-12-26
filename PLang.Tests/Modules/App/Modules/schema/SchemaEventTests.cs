namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 6 row 31: an event on <c>dict</c> runs for a review, which is one of its items.</summary>
public class SchemaEventTests : SchemaFixture
{
    // the runs of the goal bound after dict's on.create, over the one step
    private async Task<int> Births(string step)
    {
        File("review.schema.json", """
            { "title": "review", "type": "object", "properties": { "score": { "type": "integer" } }, "required": ["score"] }
            """);
        await Goal("Born", "output.write(Data=\"born;\")");
        Listen();
        await Succeeds("on.event(Event=%!app.type.dict.on.create%, When=after, Action=goal.call(Name=\"Born\"))");
        var before = Output.Length;

        await Succeeds(step);

        return Output[before..].Split("born;").Length - 1;
    }

    [Test]
    [Arguments("variable.set(Name=%x%, Value={score: 5}, Type=\"review.schema.json\")")]
    [Arguments("variable.set(Name=%x%, Value=\"{\\\"score\\\": 5}\", Type=\"review.schema.json\")")]
    [Arguments("variable.set(Name=%x%, Value=\"{\\\"score\\\": 5}\", Type={name: \"dict\", kind: \"number\"})")]
    public async Task S631_DictsCreate_RunsOnce(string step)
    {
        await Assert.That(await Births(step)).IsEqualTo(1);
    }

    [Test] // the count counts: a dict made of a text is a birth today
    public async Task S631_ADictMadeOfAText_RunsOnce()
    {
        await Assert.That(await Births("variable.set(Name=%x%, Value=\"{\\\"score\\\": 5}\", Type=\"dict\")")).IsEqualTo(1);
    }

    [Test] // it is a dict already: nothing is born
    public async Task S631_ADictSaidToBeADict_RunsNothing()
    {
        await Assert.That(await Births("variable.set(Name=%x%, Value={score: 5}, Type=\"dict\")")).IsEqualTo(0);
    }
}
