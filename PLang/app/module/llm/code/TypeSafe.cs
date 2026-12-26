using Dict = app.type.item.dict.@this;

namespace app.module.llm.code;

/// <summary>
/// Decision provider over the typesafe "systemone" service: one state, many typed questions, one
/// <see cref="decider.exchange"/>.
/// </summary>
public sealed class TypeSafe : IDecider
{
    public string Name { get; init; } = "TypeSafe";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public async Task<data.@this<Dict>> Decide(decider action)
    {
        var context = action.Context;

        // nothing asked (every step cached) — nothing to send: the answer is empty
        var questions = await action.Question.Value();
        if (questions == null || questions.CountRaw == 0) return context.Ok(new Dict(context.App.type.list[typeof(Dict)]));

        // the decider's own settings: the saved row, else the environment's, else the service's endpoint; its key as
        // asked — none, and no one gave one, sends nothing
        var setting = await context.Setting.Get<global::app.module.llm.decider.setting>();
        var key = await ((global::app.module.llm.setting.IKey)setting).Asked(context);
        if (!key.Success) return data.@this<Dict>.From(key);

        // a secret still: http sends its characters, and shows what it shows
        var secret = (await key.Value())!;
        var header = new Dictionary<string, object> { ["Authorization"] = new global::app.type.item.sensitive.@this(
            $"Bearer {secret.Characters}", $"Bearer {secret}", secret.Type) };

        return await new decider.exchange(context, (Dict)global::app.type.item.@this.Create(header, context), setting.Endpoint,
            (await action.State.Value())!, (await action.Model.Value())!).Ask(questions);
    }
}
