using sensitive = global::app.type.item.sensitive.@this;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// The rule these tests pin: a step that uses a secret gets its characters, or stops and says why; only a showing gives
/// ****. A secret here is what `ask ... secretly` answers: a sensitive value held by a variable. The steps are formal, run
/// as a goal's (<see cref="variable.NeverSetFixture"/> holds that part).
/// </summary>
public abstract class SensitiveFixture : variable.NeverSetFixture
{
    // made up, and unlike anything a message would hold by chance
    protected const string Password = "Zq7xK-only-in-the-secret";

    protected sensitive Sensitive(string characters) => new(characters, App.type.list[typeof(sensitive)]);

    protected async Task Secret(string name, string characters = Password)
        => await Ctx.Variable.Set(new global::app.data.@this(name, Sensitive(characters), context: Ctx));

    /// <summary>The program's value is a sensitive one — a test that builds a container checks it kept the secret.</summary>
    protected async Task IsSecret(string path)
    {
        var read = await new global::app.type.item.variable.parser.@this("%" + path + "%", App.type.list).Whole!.Start(Ctx);
        await Assert.That(await read.Value()).IsTypeOf<sensitive>().Because($"%{path}% should still be a secret");
    }

    /// <summary>The steps ran and the condition of the last one answered <paramref name="answer"/>.</summary>
    protected async Task Answers(string condition, bool answer)
    {
        var result = await Run("variable.set(Name=%answer%, Value=false)",
            $"condition.if({condition}) {{ variable.set(Name=%answer%, Value=true) }}");
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("answer")).IsEqualTo(answer ? "true" : "false").Because(condition);
    }

    /// <summary>The step stopped, and nothing about the error holds the secret.</summary>
    protected async Task StopsKeeping(global::app.data.@this result, params string[] secrets)
    {
        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Keeps(result, secrets.Length == 0 ? [Password] : secrets);
    }

    /// <summary>Neither the error's words nor the result as written for another or for debug holds a secret.</summary>
    protected async Task Keeps(global::app.data.@this result, params string[] secrets)
    {
        var shown = new List<string?> { result.Error?.Message, result.Error?.FixSuggestion, result.Error?.ToString() };
        foreach (var view in new[] { global::app.View.Out, global::app.View.Debug })
            shown.Add(await Written(result, view));
        foreach (var secret in secrets)
            foreach (var text in shown)
                await Assert.That(text ?? "").DoesNotContain(secret);
    }

    protected async Task<string> Written(global::app.data.@this data, global::app.View view)
    {
        using var stream = new System.IO.MemoryStream();
        await (await App.type.list.Plang.Encode(stream, data, Ctx, view)).IsSuccess();
        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }
}
