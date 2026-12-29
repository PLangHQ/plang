using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace app.parent;

/// <summary>
/// The app that started this plang — <c>%!app.parent%</c> (PlangOS's is the host plang on Windows). Its goals are
/// picked by name, <c>%!app.parent.goal["Claude"]%</c>, and called like any goal
/// (<c>call goal Claude in %!app.parent%, message=%text%</c>): the call and its arguments go up to the parent, the
/// parent runs its goal, and what comes back is the call's result. What links the two is set by what started them
/// (<see cref="Link"/>); with none, a call says there is no parent to call. The same link the other way: a plang this
/// app started (PlangOS, <c>%container.goal["Question"]%</c>) — its calls go down its input, its answers come up.
/// </summary>
public sealed class @this : global::app.type.item.@this
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<JsonElement>> waiting = new();

    /// <summary>The parent, a value of the app's parent <paramref name="type"/> — linked to none until what started
    /// this plang links it.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>How a message reaches the parent — set by what links them (PlangOS's screen sends it up beside its
    /// frames, and the parent's answer comes back down its input: <see cref="Answered"/>).</summary>
    internal Func<string, Task>? Link { get; set; }

    /// <summary>A parent written alone, in every view, says what it knows: null when nothing links this plang to one,
    /// <c>linked</c> when something does — it holds no location.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        if (Link is null) writer.Null();
        else writer.String("linked");
        return default;
    }

    /// <summary>There is a parent only when something links this plang to one (<c>if %!app.parent%</c>).</summary>
    public override bool IsTruthy() => Link is not null;

    /// <summary>With nothing that links this plang to one, the parent is empty.</summary>
    public override System.Threading.Tasks.ValueTask<bool> IsEmpty(global::app.actor.context.@this context) => new(!IsTruthy());

    /// <summary>One step by dot: <c>goal</c> — the parent's goals, picked by name.</summary>
    public override System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
        => string.Equals(key, "goal", StringComparison.OrdinalIgnoreCase)
            ? System.Threading.Tasks.ValueTask.FromResult(new global::app.data.@this(key,
                new goals(this, parent.Context.App.type.list[typeof(goals)]), parent: parent))
            : base.Get(parent, key);

    /// <summary>Runs the parent's goal <paramref name="goal"/> with its call's own <paramref name="arguments"/> (not its
    /// callers'): up to the parent, back with its result. A goal call that waits as long as a goal may (ten minutes).</summary>
    internal async Task<global::app.data.@this> Run(string goal, IEnumerable<global::app.data.@this> arguments,
        global::app.actor.context.@this context)
    {
        if (Link is not { } link)
            return context.Error(new global::app.error.@this(
                $"There is no app to call {goal} in: nothing links this plang to it", "NoParent", 404));
        var parameters = new JsonObject();
        foreach (var argument in arguments)
        {
            // an argument that can't be written (a %variable% inside it that holds nothing) is the answer: half of it
            // must not go up as if it were the whole
            var (json, failed) = await Json(await argument.Follow(context), context);
            if (failed != null) return failed;
            parameters[argument.Name] = json;
        }
        var id = Guid.NewGuid().ToString("N")[..12];
        var answer = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        waiting[id] = answer;
        try
        {
            await link(new JsonObject { ["call"] = new JsonObject { ["id"] = id, ["goal"] = goal, ["parameters"] = parameters } }.ToJsonString());
            var reply = await answer.Task.WaitAsync(TimeSpan.FromMinutes(10), context.CancellationToken);
            if (reply.TryGetProperty("error", out var error) && error.ValueKind != JsonValueKind.Null)
                return context.Error(new global::app.error.@this($"{goal} in the parent app: {Text(error)}", "ParentGoalFailed", 500));
            return reply.TryGetProperty("result", out var result) && result.ValueKind != JsonValueKind.Null
                ? context.Ok(context.Json.Parse(result.Clone()))
                : context.Ok();
        }
        catch (TimeoutException)
        {
            return context.Error(new global::app.error.@this($"{goal} in the parent app didn't answer in ten minutes", "ParentGoalTimeout", 504));
        }
        finally { waiting.TryRemove(id, out _); }
    }

    /// <summary>The parent answered a call (<c>{"reply": {id, result | error}}</c>): the call waiting on it goes on.</summary>
    internal void Answered(JsonElement reply)
    {
        if (reply.TryGetProperty("id", out var id) && id.GetString() is { } key && waiting.TryRemove(key, out var answer))
            answer.TrySetResult(reply.Clone());
    }

    /// <summary>A value as json, for the trip to the parent, a call's argument and the answer to one of its calls: what it
    /// holds, written by plang's json format, or why it can't go. A secret in it stops it, since json holds no types and it
    /// would arrive as a text.</summary>
    internal async Task<(JsonNode?, global::app.data.@this?)> Json(global::app.data.@this value, global::app.actor.context.@this context)
    {
        using var stream = new MemoryStream();
        var encoded = await context.App.type.list.Mime("application/json").Encode(stream, value, context, global::app.View.Use);
        if (!encoded.Success) return (null, encoded);
        var text = System.Text.Encoding.UTF8.GetString(stream.ToArray());
        try { return (JsonNode.Parse(text), null); }
        catch (JsonException) { return (JsonValue.Create(text), null); }
    }

    private static string Text(JsonElement e) => e.ValueKind == JsonValueKind.String ? e.GetString() ?? "" : e.ToString();

    /// <summary>The parent's goals: one picked by name is a goal that runs in the parent.</summary>
    private sealed class goals(@this parent, global::app.type.@this type) : global::app.type.item.@this(type)
    {
        public override System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this data, string key, bool isIndex)
            => Get(data, key);

        public override System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this data, string key)
            => System.Threading.Tasks.ValueTask.FromResult(new global::app.data.@this(key,
                new global::app.parent.goal.@this(key, parent, data.Context.App.type.list), parent: data));
    }
}
