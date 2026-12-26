using app.actor.context;
using app.module.http;
using PlangHttpMethod = app.module.http.HttpMethod;
using Dict = app.type.item.dict.@this;
using Number = app.type.item.number.@this;

namespace app.module.llm.code;

/// <summary>
/// Decision provider over the typesafe "systemone" service: one state, many typed questions, one
/// exchange, or two halves of it when the service says the request is too much. The request goes out through the
/// <c>http.request</c> action like every other outbound call, so it inherits the actor's channel, timeouts and
/// permission model rather than opening a socket of its own.
/// </summary>
public sealed class TypeSafe : IDecider
{
    // what the service calls a request of more tokens than it takes
    private const string TooMuch = "max_tokens_exceeded";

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
        var endpoint = setting.Endpoint.ToString();
        var state = await action.State.Value();
        var model = (await action.Model.Value()).ToString();

        // a secret still: http sends its characters, and shows what it shows
        var secret = (await key.Value())!;
        var headers = new Dictionary<string, object> { ["Authorization"] = new global::app.type.item.sensitive.@this(
            $"Bearer {secret.Characters}", $"Bearer {secret}", secret.Type) };

        return await Ask(questions);

        async Task<data.@this<Dict>> Ask(Dict questions)
        {
            var result = await Send(questions);
            if (result.Success) return await Answer(result);
            // only the service knows how much it takes; one question can't be asked in less
            return questions.CountRaw > 1 && await IsTooMuch(result) ? await Halves(questions) : data.@this<Dict>.From(result);
        }

        async Task<data.@this<Dict>> Halves(Dict questions)
        {
            var each = questions.Entries(context).ToList();
            var first = await Ask(Of(each.Take(each.Count / 2)));
            if (!first.Success) return first;
            var second = await Ask(Of(each.Skip(each.Count / 2)));
            if (!second.Success) return second;

            var answers = (await first.Value())!;
            foreach (var answer in (await second.Value())!.Entries(context)) answers = answers.Set(answer.Name, answer);
            var both = context.Ok(answers).As<Dict>();
            both.Properties.Set("usage", Sum(first.Properties["usage"], second.Properties["usage"]));
            return both;
        }

        async Task<data.@this> Send(Dict questions)
        {
            var body = new Dictionary<string, object?> { ["state"] = state, ["questions"] = questions, ["model"] = model };
            var http = new request(context)
            {
                Url = new data.@this<global::app.type.item.text.@this>("", endpoint, context: context),
                Method = new data.@this<global::app.type.item.choice.@this<PlangHttpMethod>>("", PlangHttpMethod.POST, context: context),
                Body = new data.@this("", body, context: context),
                Header = new data.@this<Dict>("", (Dict)global::app.type.item.@this.Create(headers, context), context: context),
                Unsigned = new data.@this<global::app.type.item.@bool.@this>("", true, context: context),
                Timeout = new data.@this<global::app.type.item.duration.@this>("", global::app.type.item.duration.@this.Create(System.TimeSpan.FromMinutes(2), context), context: context),
            };
            return await new global::app.goal.step.action.composed.@this(http, context).Start(context);
        }

        // The service answers {answers: {id: …}, usage: …}. The caller asked the questions, so the
        // caller gets the answers under the ids it chose; usage rides as a property rather than
        // mixing accounting into the value.
        async Task<data.@this<Dict>> Answer(data.@this result)
        {
            var answers = await (await result.Get("answers")).Value<Dict>() ?? Of([]);
            var answer = context.Ok(answers).As<Dict>();
            if (await (await result.Get("usage")).Value() is { } usage) answer.Properties.Set("usage", usage);
            return answer;
        }

        async Task<bool> IsTooMuch(data.@this refused)
            => refused.Error!.Details?.GetValueOrDefault("body") is data.@this body
               && await body.Get("detail.error_type") is { Success: true, IsInitialized: true } type
               && await (await type.Value()).Letters(context) == TooMuch;

        Dict Of(IEnumerable<data.@this> entries)
            => entries.Aggregate(new Dict(context.App.type.list[typeof(Dict)]), (dict, entry) => dict.Set(entry.Name, entry));

        // What two requests used: their numbers added, whatever the service names them.
        object? Sum(object? one, object? other)
        {
            if (one is Number first && other is Number second) return first + second;
            if (one is not Dict all || other is not Dict more) return one ?? other;
            foreach (var entry in more.Entries(context)) all = all.Set(entry.Name, Sum(all.Get(entry.Name, context)?.Peek(), entry.Peek()));
            return all;
        }
    }
}
