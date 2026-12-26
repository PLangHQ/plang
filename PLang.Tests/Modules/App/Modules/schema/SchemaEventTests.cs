namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 6 row 31: an event on <c>dict</c> runs for a review, which is one of its items.</summary>
public class SchemaEventTests : SchemaFixture
{
    private const string FromText = "variable.set(Name=%x%, Value=\"5\", Type=\"number\")";
    private const string Review = "variable.set(Name=%x%, Value={score: 5}, Type=\"review.schema.json\")";

    // the runs of the goal bound after <paramref name="type"/>'s on.create, over the one step; `first` runs before it is bound
    private async Task<int> Births(string step, string type = "dict", string? first = null)
    {
        File("review.schema.json", """
            { "title": "review", "type": "object", "properties": { "score": { "type": "integer" } }, "required": ["score"] }
            """);
        await Goal("Born", "output.write(Data=\"born;\")");
        Listen();
        if (first != null) await Succeeds(first);
        await Succeeds($"on.event(Event=%!app.type.{type}.on.create%, When=after, Action=goal.call(Name=\"Born\"))");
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

    [Test] // a plain kind, with no schema near it
    [Arguments("text", "variable.set(Name=%x%, Value=\"# hi\", Type={name: \"text\", kind: \"md\"})")]
    [Arguments("number", "variable.set(Name=%x%, Value=\"5\", Type={name: \"number\", kind: \"int\"})")]
    public async Task S631_ATypesCreate_RunsForItsKind_Once(string type, string step)
    {
        await Assert.That(await Births(step, type)).IsEqualTo(1);
    }

    [Test]
    public async Task S631_ItemsCreate_RunsForANumber_Once()
    {
        await Assert.That(await Births(FromText, "item")).IsEqualTo(1);
    }

    [Test] // a number is not a type
    public async Task S631_TypesCreate_DoesNotRunForANumber()
    {
        await Assert.That(await Births(FromText, "type")).IsEqualTo(0);
    }

    [Test] // the actor's events on dict are already loaded when it is bound
    public async Task S631_BoundAfterAReviewWasMade_TheNextRunsIt()
    {
        await Assert.That(await Births(Review, first: Review)).IsEqualTo(1);
    }
}
