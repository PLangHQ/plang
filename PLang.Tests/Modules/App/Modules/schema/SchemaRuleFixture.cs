namespace PLang.Tests.App.Modules.schema;

/// <summary>Stage 2: the rules. Most are asked of one field, <c>v</c>, of a schema written for the case.</summary>
public abstract class SchemaRuleFixture : SchemaFixture
{
    protected const string Rule = "rule.schema.json";

    protected void Field(string field)
        => File(Rule, "{ \"type\": \"object\", \"properties\": { \"v\": " + field + " } }");

    /// <summary><paramref name="value"/> is made and held.</summary>
    protected async Task Fits(string field, string value)
    {
        Field(field);
        await Made($"{{v: {value}}}", Rule);
        await Assert.That(await IsSet("form")).IsTrue();
    }

    /// <summary>Refused: the problem names the field and the word, and its message holds what is allowed.</summary>
    protected async Task Breaks(string field, string value, string word, string allowed = "", string at = "v",
        params string[] sent)
    {
        Field(field);
        await Refused($"{{v: {value}}}", Rule, sent);
        await HasProblem(at, word);
        var problem = (await Problems()).First(p => p.Field == at && p.Rule == word);
        await Assert.That(problem.Message).Contains(allowed);
    }

    /// <summary>A file that is no schema: the step stops over the file (the type itself is known), naming each of
    /// <paramref name="words"/>.</summary>
    protected async Task FileRefused(string field, params string[] words)
    {
        Field(field);
        var result = await Run(Make("{v: 1}", Rule));

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Key).IsNotEqualTo("UnknownType").Because(result.Error.Message);
        foreach (var word in words)
            await Assert.That(result.Error.Message).Contains(word);
    }

    /// <summary>The work ends within <paramref name="seconds"/>. The bound tells an answer from a stall, not a fast one
    /// from a slow one: other work shares the machine.</summary>
    protected static Task Within(int seconds, Func<Task> work)
        => Task.Run(work).WaitAsync(TimeSpan.FromSeconds(seconds));

    protected async Task Is(string name, string type, bool answer)
    {
        await Succeeds("variable.set(Name=%is%, Value=false)",
            $"condition.if(Left=%{name}%, Operator=\"is\", Right=\"{type}\") {{ variable.set(Name=%is%, Value=true) }}");
        await Assert.That(await Text("is")).IsEqualTo(answer ? "true" : "false").Because($"%{name}% is {type}");
    }
}
