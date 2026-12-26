using app.module.http;
using PlangHttpMethod = app.module.http.HttpMethod;
using Dict = app.type.item.dict.@this;
using Number = app.type.item.number.@this;
using Text = app.type.item.text.@this;

namespace app.module.llm;

public partial class decider
{
    /// <summary>
    /// What one decider asks the service: any questions, each time about the same <paramref name="state"/>, of the same
    /// <paramref name="model"/>, at <paramref name="endpoint"/> with <paramref name="header"/>. The request goes out through
    /// the <c>http.request</c> action like every other outbound call, so it inherits the actor's channel, timeouts and
    /// permission model rather than opening a socket of its own.
    /// </summary>
    internal sealed class exchange(actor.context.@this context, Dict header, Text endpoint, Text state, Text model)
    {
        // what the service calls a request of more tokens than it takes
        private const string TooMuch = "max_tokens_exceeded";

        /// <summary>The answers to <paramref name="questions"/>, each under its question's id, and what they used: from one
        /// request, or from two halves of it when the service says it is too much.</summary>
        internal async Task<data.@this<Dict>> Ask(Dict questions)
        {
            var result = await Send(questions);
            if (result.Success) return await Answer(result);
            // only the service knows how much it takes; one question can't be asked in less
            return questions.CountRaw > 1 && await IsTooMuch(result) ? await Halves(questions) : data.@this<Dict>.From(result);
        }

        private async Task<data.@this<Dict>> Halves(Dict questions)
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

        private async Task<data.@this> Send(Dict questions)
        {
            var body = new Dictionary<string, object?> { ["state"] = state, ["questions"] = questions, ["model"] = model };
            var http = new request(context)
            {
                Url = new data.@this<Text>("", endpoint, context: context),
                Method = new data.@this<global::app.type.item.choice.@this<PlangHttpMethod>>("", PlangHttpMethod.POST, context: context),
                Body = new data.@this("", body, context: context),
                Header = new data.@this<Dict>("", header, context: context),
                Unsigned = new data.@this<global::app.type.item.@bool.@this>("", true, context: context),
                Timeout = new data.@this<global::app.type.item.duration.@this>("", global::app.type.item.duration.@this.Create(System.TimeSpan.FromMinutes(2), context), context: context),
            };
            return await new global::app.goal.step.action.composed.@this(http, context).Start(context);
        }

        // The service answers {answers: {id: …}, usage: …}. The caller asked the questions, so the
        // caller gets the answers under the ids it chose; usage rides as a property rather than
        // mixing accounting into the value.
        private async Task<data.@this<Dict>> Answer(data.@this result)
        {
            var answers = await (await result.Get("answers")).Value<Dict>() ?? Of([]);
            var answer = context.Ok(answers).As<Dict>();
            if (await (await result.Get("usage")).Value() is { } usage) answer.Properties.Set("usage", usage);
            return answer;
        }

        private async Task<bool> IsTooMuch(data.@this refused)
            => refused.Error!.Details?.GetValueOrDefault("body") is data.@this body
               && await body.Get("detail.error_type") is { Success: true, IsInitialized: true } type
               && await (await type.Value()).Letters(context) == TooMuch;

        private Dict Of(IEnumerable<data.@this> entries)
            => entries.Aggregate(new Dict(context.App.type.list[typeof(Dict)]), (dict, entry) => dict.Set(entry.Name, entry));

        // What two requests used: their numbers added, whatever the service names them.
        private object? Sum(object? one, object? other)
        {
            if (one is Number first && other is Number second) return first + second;
            if (one is not Dict all || other is not Dict more) return one ?? other;
            foreach (var entry in more.Entries(context)) all = all.Set(entry.Name, Sum(all.Get(entry.Name, context)?.Peek(), entry.Peek()));
            return all;
        }
    }
}
